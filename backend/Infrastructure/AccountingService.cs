using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using UrbanMart.Application;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed class AccountingService(StoreDb db, IJournalPostingService journals, TimeProvider time, IConfiguration config)
{
    public string SupplierState => config["Accounting:SupplierState"] ?? "36";

    public async Task SaleAsync(string referenceType, string referenceId, decimal gross, decimal gst,
        IReadOnlyList<(int ProductId, int Qty)> items, bool credit, bool issueStock, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("A sale requires an enclosing transaction.");
        var lines = new List<JournalLineRequest> { new(credit ? 2 : 1, gross, 0), new(7, 0, gross - gst) };
        if (gst > 0) lines.Add(new(5, 0, gst, "GST"));
        decimal cogs = 0;
        if (issueStock)
        {
            foreach (var item in items)
            {
                var cost = await db.Set<ProductAverageCost>().SingleOrDefaultAsync(x => x.ProductId == item.ProductId, ct);
                if (cost is null) throw new InvalidOperationException("Configure inventory valuation before selling this product.");
                cogs += AccountingRules.Money(cost.AverageCost * item.Qty);
                db.Add(new StockMovement { ProductId = item.ProductId, Qty = -item.Qty, UnitCost = cost.AverageCost,
                    MovementType = "Issue", ReferenceType = referenceType, ReferenceId = referenceId, CreatedAt = time.GetUtcNow() });
            }
        }
        if (cogs > 0)
        {
            lines.Add(new(8, cogs, 0));
            lines.Add(new(3, 0, cogs));
        }
        await journals.PostAsync(new(time.GetUtcNow(), referenceType, referenceId, "Sale confirmation", lines), ct);
    }

    public async Task<int> ReceiveAsync(StockReceipt request, CancellationToken ct)
    {
        if (request.Quantity <= 0 || request.UnitCost <= 0 || request.ProductId <= 0 || request.TaxRate is < 0 or > 100
            || string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Length > 80)
            throw new FluentValidation.ValidationException("Invalid stock receipt.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var product = await db.Products.SingleAsync(x => x.Id == request.ProductId, ct);
        var average = await db.Set<ProductAverageCost>().SingleOrDefaultAsync(x => x.ProductId == product.Id, ct);
        if (average is null && product.Stock > 0)
            throw new FluentValidation.ValidationException("Existing stock requires an opening valuation.");
        average ??= new ProductAverageCost { ProductId = product.Id };
        if (db.Entry(average).State == EntityState.Detached) db.Add(average);
        average.AverageCost = AccountingRules.Average(average.AverageCost, product.Stock, request.UnitCost, request.Quantity);
        average.LastUpdated = time.GetUtcNow();
        product.Stock += request.Quantity;
        var net = AccountingRules.Money(request.Quantity * request.UnitCost);
        var tax = AccountingRules.Tax(net, request.TaxRate, false);
        var lines = new List<JournalLineRequest> { new(3, net, 0), new(4, 0, tax.Total) };
        if (tax.Total > net) lines.Add(new(6, tax.Total - net, 0, "GST"));
        db.Add(new StockMovement { ProductId = product.Id, Qty = request.Quantity, UnitCost = request.UnitCost,
            ReferenceType = "PurchaseReceipt", ReferenceId = request.Reference, MovementType = "Receipt", CreatedAt = time.GetUtcNow() });
        var id = await journals.PostAsync(new(time.GetUtcNow(), "PurchaseReceipt", request.Reference, "Stock received", lines), ct);
        await tx.CommitAsync(ct);
        return id;
    }
}
public sealed record StockReceipt(int ProductId, int Quantity, decimal UnitCost, decimal TaxRate, string Reference);

public sealed record InvoiceReceiptRequest(int InvoiceId, decimal Amount, string Reference);
public sealed record GatewayFeeRequest(decimal Amount, string Reference);
public sealed class SettlementService(StoreDb db, IJournalPostingService journals, TimeProvider time)
{
    public async Task<int> ReceiveAsync(InvoiceReceiptRequest request, CancellationToken ct)
    {
        if (request.InvoiceId <= 0 || request.Amount <= 0 || request.Amount != AccountingRules.Money(request.Amount)
            || string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Length > 80)
            throw new FluentValidation.ValidationException("Invalid payment receipt.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var invoice = await db.Set<ARInvoice>().SingleAsync(x => x.Id == request.InvoiceId, ct);
        if (request.Amount > invoice.TotalAmount - invoice.AmountPaid)
            throw new FluentValidation.ValidationException("Receipt exceeds the invoice balance.");
        invoice.AmountPaid += request.Amount;
        invoice.Status = invoice.AmountPaid == invoice.TotalAmount ? "Paid" : "PartiallyPaid";
        if (invoice.Status == "Paid")
            (await db.Set<SalesOrder>().SingleAsync(x => x.Id == invoice.SalesOrderId, ct)).Status = "Paid";
        var journal = await journals.PostAsync(new(time.GetUtcNow(), "ARReceipt", request.Reference,
            "Invoice payment receipt", [new(1, request.Amount, 0), new(2, 0, request.Amount)]), ct);
        await tx.CommitAsync(ct);
        return journal;
    }
    public async Task<int> FeeAsync(GatewayFeeRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0 || request.Amount != AccountingRules.Money(request.Amount)
            || string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Length > 80)
            throw new FluentValidation.ValidationException("Invalid gateway fee.");
        return await journals.PostAsync(new(time.GetUtcNow(), "GatewayFee", request.Reference,
            "Payment gateway fee", [new(9, request.Amount, 0), new(1, 0, request.Amount)]), ct);
    }
}
