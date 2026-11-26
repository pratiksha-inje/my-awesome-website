using System.ComponentModel;
using ModelContextProtocol.Server;
using UrbanMart.Application;
using UrbanMart.Infrastructure;

namespace UrbanMart.McpServer;

[McpServerToolType]
public sealed class CommerceTools(ICommerceReader reader, IHttpContextAccessor contexts, B2BService b2b)
{
    [McpServerTool(Name = "get_product_catalog", ReadOnly = true, Destructive = false)]
    [Description("Read up to 100 catalog products using optional category slug and search text.")]
    public Task<IReadOnlyList<CatalogToolItem>> Catalog(string? category = null, string? search = null, CancellationToken ct = default) =>
        reader.CatalogAsync(category, search, ct);

    [McpServerTool(Name = "get_stock_level", ReadOnly = true, Destructive = false)]
    [Description("Read available stock for a product ID.")]
    public async Task<object> Stock(int productId, CancellationToken ct) =>
        new { productId, stock = await reader.StockAsync(productId, ct) };

    [McpServerTool(Name = "get_order_status", ReadOnly = true, Destructive = false)]
    [Description("Read an order belonging to the authenticated customer's email.")]
    public Task<OrderToolView?> Order(int orderId, string userEmail, CancellationToken ct)
    {
        var principal = contexts.HttpContext!.User;
        if (!principal.IsInRole("AccountingAdmin") && principal.FindFirst("email")?.Value != userEmail)
            throw new UnauthorizedAccessException();
        return reader.OrderAsync(orderId, userEmail, ct);
    }

    [McpServerTool(Name = "get_trial_balance", ReadOnly = true, Destructive = false)]
    [Description("Read a monthly trial balance, using yyyy-MM. Requires AccountingAdmin.")]
    public Task<TrialToolView> Trial(string fiscalPeriod, CancellationToken ct)
    {
        if (!contexts.HttpContext!.User.IsInRole("AccountingAdmin")) throw new UnauthorizedAccessException();
        return reader.TrialAsync(fiscalPeriod, ct);
    }

    [McpServerTool(Name = "get_credit_exposure", ReadOnly = true, Destructive = false)]
    [Description("Read credit exposure for an organization accessible to the authenticated buyer.")]
    public async Task<CreditView> Credit(int buyerOrganizationId, CancellationToken ct)
    {
        var principal = contexts.HttpContext!.User;
        if (!principal.IsInRole("AccountingAdmin") &&
            await b2b.MembershipAsync(principal.FindFirst("email")?.Value ?? "", buyerOrganizationId, ct) is null)
            throw new UnauthorizedAccessException();
        return await reader.CreditAsync(buyerOrganizationId, ct);
    }
}
