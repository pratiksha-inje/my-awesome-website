using Microsoft.EntityFrameworkCore;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed record AccountBalance(string Code, string Name, string Type, decimal Debit, decimal Credit);
public sealed record TrialBalance(DateTimeOffset From, DateTimeOffset To, IReadOnlyList<AccountBalance> Accounts, decimal Debits, decimal Credits);
public sealed record ProfitLoss(decimal Revenue, decimal Expenses, decimal Profit);
public sealed record BalanceSheet(decimal Assets, decimal Liabilities, decimal Equity, decimal CurrentEarnings);
public sealed record GstSummary(decimal Output, decimal Input, decimal Payable);

public sealed class FinancialReports(StoreDb db)
{
    public async Task<TrialBalance> TrialAsync(DateTimeOffset start, DateTimeOffset to, CancellationToken ct)
    {
        if (start > to) throw new FluentValidation.ValidationException("Start date must be before end date.");
        var lines = from line in db.Set<JournalLine>()
                    join entry in db.Set<JournalEntry>() on line.JournalEntryId equals entry.Id
                    where entry.Posted && entry.EntryDate >= start && entry.EntryDate <= to
                    group line by line.AccountId into groupLines
                    select new { Id = groupLines.Key, Debit = groupLines.Sum(x => x.Debit), Credit = groupLines.Sum(x => x.Credit) };
        var accounts = await (from account in db.Set<Account>()
            join total in lines on account.Id equals total.Id into totals
            from total in totals.DefaultIfEmpty()
            orderby account.Code
            select new AccountBalance(account.Code, account.Name, account.Type,
                (decimal?)total.Debit ?? 0, (decimal?)total.Credit ?? 0)).ToListAsync(ct);
        return new(start, to, accounts, accounts.Sum(x => x.Debit), accounts.Sum(x => x.Credit));
    }

    public async Task<ProfitLoss> ProfitAsync(DateTimeOffset start, DateTimeOffset to, CancellationToken ct)
    {
        var trial = await TrialAsync(start, to, ct);
        var revenue = trial.Accounts.Where(x => x.Type == "Revenue").Sum(x => x.Credit - x.Debit);
        var expense = trial.Accounts.Where(x => x.Type == "Expense").Sum(x => x.Debit - x.Credit);
        return new(revenue, expense, revenue - expense);
    }

    public async Task<BalanceSheet> BalanceAsync(DateTimeOffset asOf, CancellationToken ct)
    {
        var trial = await TrialAsync(DateTimeOffset.UnixEpoch, asOf, ct);
        decimal Net(string type) => trial.Accounts.Where(x => x.Type == type).Sum(x => x.Debit - x.Credit);
        return new(Net("Asset"), -Net("Liability"), -Net("Equity"), -Net("Revenue") - Net("Expense"));
    }

    public async Task<GstSummary> GstAsync(DateTimeOffset start, DateTimeOffset to, CancellationToken ct)
    {
        var trial = await TrialAsync(start, to, ct);
        var output = trial.Accounts.Where(x => x.Code == "2100").Sum(x => x.Credit - x.Debit);
        var input = trial.Accounts.Where(x => x.Code == "2200").Sum(x => x.Debit - x.Credit);
        return new(output, input, output - input);
    }
}
