using System.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UrbanMart.Application;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed class CreditLimitException(CreditView credit) : Exception("Credit limit exceeded. Contact your organization approver.")
{
    public CreditView Credit { get; } = credit;
}
public sealed class B2BService(StoreDb db, AccountingService accounting, TimeProvider time)
{
    public async Task<CreditView> CreditAsync(int id, CancellationToken ct)
    {
        var org = await db.Set<BuyerOrganization>().SingleAsync(x => x.Id == id && x.IsActive, ct);
        var invoices = await (from invoice in db.Set<ARInvoice>()
                              join order in db.Set<SalesOrder>() on invoice.SalesOrderId equals order.Id
                              where order.OrganizationId == id && (invoice.Status == "Open" || invoice.Status == "PartiallyPaid")
                              select (decimal?)(invoice.TotalAmount - invoice.AmountPaid)).SumAsync(ct) ?? 0;
        var pending = await db.Set<SalesOrder>().Where(x => x.OrganizationId == id &&
            (x.Status == "Approved" || x.Status == "Posted") &&
            !db.Set<ARInvoice>().Any(i => i.SalesOrderId == x.Id)).SumAsync(x => (decimal?)x.TotalAmount, ct) ?? 0;
        return new(id, org.Name, org.CreditLimit, invoices + pending, org.CreditLimit - invoices - pending, org.PaymentTermsDays);
    }

    public async Task<BuyerUser?> MembershipAsync(string email, int orgId, CancellationToken ct) =>
        await db.Set<BuyerUser>().SingleOrDefaultAsync(x => x.Email == email && x.OrganizationId == orgId && x.IsActive, ct);

    public async Task<object> PricesAsync(int orgId, CancellationToken ct)
    {
        var org = await db.Set<BuyerOrganization>().SingleAsync(x => x.Id == orgId && x.IsActive, ct);
        return await (from item in db.Set<PriceListItem>()
                      join list in db.Set<PriceList>() on item.PriceListId equals list.Id
                      join product in db.Products on item.ProductId equals product.Id
                      where item.PriceListId == org.PriceListId && list.IsActive
                      select new { product.Id, product.Name, product.Stock, product.ImageUrl,
                          item.ContractPrice, item.MinimumQuantity, item.PackSize, product.TaxRate, product.HSNCode }).ToListAsync(ct);
    }

    public async Task<SalesOrder> CreateAsync(string email, B2BOrderRequest request, CancellationToken ct)
    {
        await new B2BValidator().ValidateAndThrowAsync(request, ct);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        // Serialize competing orders for one organization before reading exposure.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT Id FROM BuyerOrganizations WITH (UPDLOCK, HOLDLOCK) WHERE Id = {request.OrganizationId}", ct);
        var member = await MembershipAsync(email, request.OrganizationId, ct)
            ?? throw new UnauthorizedAccessException();
        var org = await db.Set<BuyerOrganization>().SingleAsync(x => x.Id == request.OrganizationId && x.IsActive, ct);
        if (org.PaymentTermsDays <= 0) throw new ValidationException("This credit checkout requires payment terms greater than zero. Use prepaid checkout.");
        var requestHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(request))));
        if (request.RequestId is not null)
        {
            var existing = await db.Set<SalesOrder>().SingleOrDefaultAsync(
                x => x.OrganizationId == org.Id && x.RequestId == request.RequestId, ct);
            if (existing is not null)
            {
                if (existing.RequestHash != requestHash) throw new ValidationException("Request ID was already used for a different order.");
                return existing;
            }
        }
        var list = await db.Set<PriceList>().SingleAsync(x => x.Id == org.PriceListId && x.IsActive, ct);
        var ids = request.Items.Select(x => x.ProductId).ToArray();
        var prices = await db.Set<PriceListItem>().Where(x => x.PriceListId == list.Id && ids.Contains(x.ProductId)).ToDictionaryAsync(x => x.ProductId, ct);
        var products = await db.Products.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var order = new SalesOrder { OrganizationId = org.Id, BuyerUserId = member.Id,
            RequestId = request.RequestId, RequestHash = requestHash, PaymentTermsDays = org.PaymentTermsDays, Address = request.Address.Trim(),
            PlaceOfSupply = request.PlaceOfSupply, CreatedAt = time.GetUtcNow() };
        foreach (var item in request.Items)
        {
            if (!prices.TryGetValue(item.ProductId, out var price) || !products.TryGetValue(item.ProductId, out var product)
                || item.Quantity < price.MinimumQuantity || item.Quantity % price.PackSize != 0 || item.Quantity > product.Stock)
                throw new ValidationException("Check contract pricing, stock, minimum quantities and pack sizes.");
            var split = AccountingRules.Tax(price.ContractPrice * item.Quantity, product.TaxRate, request.PlaceOfSupply != accounting.SupplierState);
            order.Items.Add(new SalesOrderItem { ProductId = product.Id, Qty = item.Quantity,
                UnitPrice = price.ContractPrice, TaxRate = product.TaxRate, HSNCode = product.HSNCode,
                CGST = split.CGST, SGST = split.SGST, IGST = split.IGST });
            order.TotalAmount += split.Total;
        }
        var credit = await CreditAsync(org.Id, ct);
        if (!AccountingRules.WithinCredit(credit.CreditLimit, credit.CreditExposure, order.TotalAmount))
            throw new CreditLimitException(credit);
        db.Add(order);
        await db.SaveChangesAsync(ct);
        var invoiceDate = time.GetUtcNow();
        db.Add(new ARInvoice { SalesOrderId = order.Id, InvoiceNumber = $"UM-{order.Id:D8}",
            InvoiceDate = invoiceDate, DueDate = invoiceDate.AddDays(org.PaymentTermsDays), TotalAmount = order.TotalAmount });
        foreach (var item in order.Items) products[item.ProductId].Stock -= item.Qty;
        order.Status = "Invoiced";
        await accounting.SaleAsync("B2B", order.Id.ToString(), order.TotalAmount,
            order.Items.Sum(x => x.CGST + x.SGST + x.IGST),
            order.Items.Select(x => (x.ProductId, x.Qty)).ToArray(), true, true, ct);
        await tx.CommitAsync(ct);
        return order;
    }
}
