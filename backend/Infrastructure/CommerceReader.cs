using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UrbanMart.Application;

namespace UrbanMart.Infrastructure;

public sealed class CommerceReader(StoreDb db, FinancialReports reports, B2BService b2b) : ICommerceReader
{
    public async Task<IReadOnlyList<CatalogToolItem>> CatalogAsync(string? category, string? search, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category.Slug == category);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search));
        return await query.OrderBy(x => x.Id).Take(100).Select(x => new CatalogToolItem(x.Id, x.Name, x.Price, x.Stock)).ToListAsync(ct);
    }
    public Task<int?> StockAsync(int id, CancellationToken ct) => db.Products.Where(x => x.Id == id).Select(x => (int?)x.Stock).SingleOrDefaultAsync(ct);
    public Task<OrderToolView?> OrderAsync(int id, string email, CancellationToken ct) =>
        (from order in db.Orders join user in db.Users on order.UserId equals user.Id
         where order.Id == id && user.Email == email
         select new OrderToolView(order.Id, order.Status, order.TotalAmount)).SingleOrDefaultAsync(ct);
    public async Task<TrialToolView> TrialAsync(string fiscalPeriod, CancellationToken ct)
    {
        if (!DateTime.TryParseExact(fiscalPeriod, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            throw new ArgumentException("Use yyyy-MM.");
        var start = new DateTimeOffset(DateTime.SpecifyKind(month, DateTimeKind.Utc));
        var trial = await reports.TrialAsync(start, start.AddMonths(1).AddTicks(-1), ct);
        return new(fiscalPeriod, trial.Accounts.Select(x => new TrialToolRow(x.Code, x.Name, x.Debit, x.Credit)).ToArray(), trial.Debits, trial.Credits);
    }
    public Task<CreditView> CreditAsync(int organizationId, CancellationToken ct) => b2b.CreditAsync(organizationId, ct);
}
