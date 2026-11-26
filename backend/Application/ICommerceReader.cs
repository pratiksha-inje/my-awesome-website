namespace UrbanMart.Application;

public sealed record CatalogToolItem(int Id, string Name, decimal Price, int Stock);
public sealed record OrderToolView(int Id, string Status, decimal TotalAmount);
public sealed record TrialToolRow(string Code, string Name, decimal Debit, decimal Credit);
public sealed record TrialToolView(string FiscalPeriod, IReadOnlyList<TrialToolRow> Accounts, decimal Debits, decimal Credits);
public interface ICommerceReader
{
    Task<IReadOnlyList<CatalogToolItem>> CatalogAsync(string? category, string? search, CancellationToken ct);
    Task<int?> StockAsync(int id, CancellationToken ct);
    Task<OrderToolView?> OrderAsync(int id, string email, CancellationToken ct);
    Task<TrialToolView> TrialAsync(string fiscalPeriod, CancellationToken ct);
    Task<CreditView> CreditAsync(int organizationId, CancellationToken ct);
}
