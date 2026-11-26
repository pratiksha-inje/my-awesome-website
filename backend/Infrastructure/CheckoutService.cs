using System.Data;
using Microsoft.EntityFrameworkCore;
using UrbanMart.Application;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed class CheckoutService(StoreDb db, IPaymentGateway gateway, TimeProvider time, AccountingService accounting)
{
    public async Task<PaymentOrder?> CreateAsync(int userId, AddressRequest address, CancellationToken ct)
    {
        var items = await db.Carts.Where(x => x.UserId == userId)
            .SelectMany(x => x.Items).Include(x => x.Product).ToListAsync(ct);
        if (items.Count == 0 || items.Any(x => x.Product.Stock < x.Qty)) return null;

        var productIds = items.Select(x => x.ProductId).ToArray();
        if (await db.Set<UrbanMart.Domain.ProductAverageCost>().CountAsync(x => productIds.Contains(x.ProductId), ct) != productIds.Length)
            throw new FluentValidation.ValidationException("Inventory valuation is not configured for this cart.");
        var order = new Order
        {
            UserId = userId,
            CreatedAt = time.GetUtcNow(),
            Recipient = address.Recipient.Trim(),
            Address = address.Address.Trim(),
            City = address.City.Trim(),
            PostalCode = address.PostalCode,
            TotalAmount = items.Sum(x => x.Qty * x.Product.Price),
            Items = items.Select(x => new OrderItem
            {
                ProductId = x.ProductId, ProductName = x.Product.Name, Qty = x.Qty, UnitPrice = x.Product.Price,
                TaxRate = x.Product.TaxRate, HSNCode = x.Product.HSNCode
            }).ToList()
        };
        order.PlaceOfSupply = address.PlaceOfSupply ?? accounting.SupplierState;
        foreach (var item in order.Items)
        {
            var tax = AccountingRules.Tax(item.Qty * item.UnitPrice, item.TaxRate,
                order.PlaceOfSupply != accounting.SupplierState, inclusive: true);
            item.CGST = tax.CGST;
            item.SGST = tax.SGST;
            item.IGST = tax.IGST;
        }
        var amount = checked((long)(order.TotalAmount * 100m));
        var publicKey = gateway.PublicKey;
        order.RazorpayOrderId = await gateway.CreateOrderAsync(amount, Guid.NewGuid().ToString("N"), ct);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return new PaymentOrder(order.RazorpayOrderId, amount, "INR", publicKey);
    }

    public async Task<OrderView?> VerifyAsync(int userId, VerifyPaymentRequest request, CancellationToken ct)
    {
        if (!gateway.VerifySignature(request)) return null;
        var candidate = await db.Orders.AsNoTracking().SingleOrDefaultAsync(
            x => x.UserId == userId && x.RazorpayOrderId == request.RazorpayOrderId, ct);
        if (candidate is null) return null;

        if (candidate.Status == "Paid")
        {
            var saved = await db.Payments.AnyAsync(x => x.OrderId == candidate.Id
                && x.RazorpayPaymentId == request.RazorpayPaymentId, ct);
            return saved ? await LoadOrderAsync(userId, candidate.Id, ct) : null;
        }

        if (!await gateway.IsCapturedAsync(request.RazorpayOrderId, request.RazorpayPaymentId,
            checked((long)(candidate.TotalAmount * 100m)), ct)) return null;

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.Id == candidate.Id, ct);
        if (await db.Payments.AnyAsync(x => x.OrderId == order.Id, ct))
        {
            var existing = await db.Payments.AnyAsync(x => x.OrderId == order.Id
                && x.RazorpayPaymentId == request.RazorpayPaymentId, ct);
            await tx.CommitAsync(ct);
            return existing ? ToView(order) : null;
        }

        // Preserve captured payments even when manual fulfillment is needed for an inventory conflict.
        var productIds = order.Items.Select(x => x.ProductId).ToArray();
        var products = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var hasStock = order.Items.All(x => products.TryGetValue(x.ProductId, out var product) && product.Stock >= x.Qty);
        order.Status = hasStock ? "Paid" : "FulfillmentReview";
        if (hasStock)
            foreach (var item in order.Items) products[item.ProductId].Stock -= item.Qty;

        var cart = await db.Carts.Include(x => x.Items).SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (cart is not null)
        {
            foreach (var item in order.Items)
            {
                var line = cart.Items.SingleOrDefault(x => x.ProductId == item.ProductId);
                if (line is null) continue;
                if (line.Qty <= item.Qty) db.CartItems.Remove(line);
                else line.Qty -= item.Qty;
            }
        }

        db.Payments.Add(new Payment
        {
            OrderId = order.Id, RazorpayOrderId = request.RazorpayOrderId,
            RazorpayPaymentId = request.RazorpayPaymentId, Signature = request.RazorpaySignature,
            Amount = order.TotalAmount, Status = "Captured", CreatedAt = time.GetUtcNow()
        });
        await accounting.SaleAsync("B2C", order.Id.ToString(), order.TotalAmount,
            order.Items.Sum(x => x.CGST + x.SGST + x.IGST),
            order.Items.Select(x => (x.ProductId, x.Qty)).ToArray(), false, hasStock, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToView(order);
    }

    public async Task<OrderView?> LoadOrderAsync(int userId, int id, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Id == id, ct);
        return order is null ? null : ToView(order);
    }

    public static OrderView ToView(Order order) => new(order.Id, order.TotalAmount, order.Status, order.CreatedAt,
        order.Items.Select(x => new OrderLine(x.ProductId, x.ProductName, x.Qty, x.UnitPrice)).ToList());
}
