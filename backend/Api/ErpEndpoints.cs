using System.Security.Claims;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UrbanMart.Application;
using UrbanMart.Domain;
using UrbanMart.Infrastructure;

namespace UrbanMart.Api;

public static class ErpEndpoints
{
    public static void MapErp(this WebApplication app)
    {
        var b2b = app.MapGroup("/api/b2b").RequireAuthorization("B2B").WithTags("B2B");
        b2b.MapGet("/organizations", async (HttpContext ctx, StoreDb db, CancellationToken ct) =>
            await (from member in db.Set<BuyerUser>() join org in db.Set<BuyerOrganization>() on member.OrganizationId equals org.Id
                   where member.Email == Email(ctx) && member.IsActive && org.IsActive
                   select new { org.Id, org.Name, org.PaymentTermsDays }).ToListAsync(ct));
        b2b.MapGet("/credit-status/{orgId:int}", async (int orgId, HttpContext ctx, B2BService service, CancellationToken ct) =>
            await service.MembershipAsync(Email(ctx), orgId, ct) is null ? Results.Forbid() : Results.Ok(await service.CreditAsync(orgId, ct)));
        b2b.MapGet("/price-list/{orgId:int}", async (int orgId, HttpContext ctx, B2BService service, CancellationToken ct) =>
            await service.MembershipAsync(Email(ctx), orgId, ct) is null ? Results.Forbid() : Results.Ok(await service.PricesAsync(orgId, ct)));
        b2b.MapGet("/orders", async (int orgId, HttpContext ctx, B2BService service, StoreDb db, CancellationToken ct) =>
            await service.MembershipAsync(Email(ctx), orgId, ct) is null ? Results.Forbid() : Results.Ok(
                await db.Set<SalesOrder>().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.Id).Take(100).ToListAsync(ct)));
        b2b.MapGet("/orders/{id:int}", async (int id, HttpContext ctx, B2BService service, StoreDb db, CancellationToken ct) =>
        {
            var order = await db.Set<SalesOrder>().AsNoTracking().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct);
            if (order is null) return Results.NotFound();
            if (await service.MembershipAsync(Email(ctx), order.OrganizationId, ct) is null) return Results.Forbid();
            var invoice = await db.Set<ARInvoice>().SingleOrDefaultAsync(x => x.SalesOrderId == id, ct);
            return Results.Ok(new { order, invoice });
        });
        b2b.MapGet("/invoices", async (int orgId, HttpContext ctx, B2BService service, StoreDb db, CancellationToken ct) =>
        {
            if (await service.MembershipAsync(Email(ctx), orgId, ct) is null) return Results.Forbid();
            return Results.Ok(await (from invoice in db.Set<ARInvoice>() join order in db.Set<SalesOrder>() on invoice.SalesOrderId equals order.Id
                where order.OrganizationId == orgId orderby invoice.DueDate select invoice).Take(100).ToListAsync(ct));
        });
        b2b.MapPost("/orders", async (B2BOrderRequest request, HttpContext ctx, B2BService service, CancellationToken ct) =>
        {
            var order = await service.CreateAsync(Email(ctx), request, ct);
            return Results.Created($"/api/b2b/orders/{order.Id}", new { order.Id, order.Status, order.TotalAmount });
        });

        var accounting = app.MapGroup("/api/accounting").RequireAuthorization("AccountingAdmin").WithTags("Accounting");
        accounting.MapGet("/accounts", (StoreDb db, CancellationToken ct) => db.Set<Account>().OrderBy(x => x.Code).ToListAsync(ct));
        accounting.MapGet("/trial-balance", (DateTimeOffset from, DateTimeOffset to, FinancialReports reports, CancellationToken ct) => reports.TrialAsync(from, to, ct));
        accounting.MapGet("/profit-loss", (DateTimeOffset from, DateTimeOffset to, FinancialReports reports, CancellationToken ct) => reports.ProfitAsync(from, to, ct));
        accounting.MapGet("/balance-sheet", (DateTimeOffset asOf, FinancialReports reports, CancellationToken ct) => reports.BalanceAsync(asOf, ct));
        accounting.MapGet("/gst-summary", (DateTimeOffset from, DateTimeOffset to, FinancialReports reports, CancellationToken ct) => reports.GstAsync(from, to, ct));
        accounting.MapGet("/journal-entries", async (DateTimeOffset from, DateTimeOffset to, StoreDb db, CancellationToken ct) =>
        {
            if (from > to) throw new ValidationException("Invalid date range.");
            return await db.Set<JournalEntry>().AsNoTracking().Where(x => x.Posted && x.EntryDate >= from && x.EntryDate <= to)
                .Include(x => x.Lines).OrderByDescending(x => x.Id).Take(500).ToListAsync(ct);
        });
        accounting.MapPost("/journal-entries", async (JournalEntryRequest request, IJournalPostingService journals, CancellationToken ct) =>
            Results.Ok(new { id = await journals.PostAsync(request, ct) }));
        accounting.MapPost("/invoice-receipts", async (InvoiceReceiptRequest request, SettlementService service, CancellationToken ct) =>
            Results.Ok(new { journalId = await service.ReceiveAsync(request, ct) }));
        accounting.MapPost("/gateway-fees", async (GatewayFeeRequest request, SettlementService service, CancellationToken ct) =>
            Results.Ok(new { journalId = await service.FeeAsync(request, ct) }));
        accounting.MapPost("/stock-receipts", async (StockReceipt request, AccountingService service, CancellationToken ct) =>
            Results.Ok(new { journalId = await service.ReceiveAsync(request, ct) }));
    }
    private static string Email(HttpContext ctx) => ctx.User.FindFirstValue("email") ?? throw new UnauthorizedAccessException();
}
