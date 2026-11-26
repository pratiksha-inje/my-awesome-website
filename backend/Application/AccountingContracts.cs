using FluentValidation;

namespace UrbanMart.Application;

public sealed record JournalLineRequest(int AccountId, decimal Debit, decimal Credit, string? TaxCode = null);
public sealed record JournalEntryRequest(DateTimeOffset EntryDate, string ReferenceType, string ReferenceId,
    string Description, IReadOnlyList<JournalLineRequest> Lines);
public interface IJournalPostingService
{
    Task<int> PostAsync(JournalEntryRequest request, CancellationToken ct = default);
}
public sealed record CreditView(int OrganizationId, string Name, decimal CreditLimit, decimal CreditExposure,
    decimal AvailableCredit, int PaymentTermsDays);
public sealed record B2BLineRequest(int ProductId, int Quantity);
public sealed record B2BOrderRequest(int OrganizationId, string Address, string PlaceOfSupply, IReadOnlyList<B2BLineRequest> Items, Guid? RequestId = null);
public sealed record TaxSplit(decimal Net, decimal CGST, decimal SGST, decimal IGST)
{
    public decimal Total => Net + CGST + SGST + IGST;
}
public static class AccountingRules
{
    public static decimal Money(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    public static TaxSplit Tax(decimal amount, decimal rate, bool interstate, bool inclusive = false)
    {
        if (amount < 0 || rate < 0 || rate > 100) throw new ArgumentOutOfRangeException(nameof(amount));
        var net = inclusive ? Money(amount / (1 + rate / 100m)) : Money(amount);
        var tax = inclusive ? amount - net : Money(net * rate / 100m);
        var cgst = interstate ? 0 : Money(tax / 2);
        return new(net, cgst, interstate ? 0 : tax - cgst, interstate ? tax : 0);
    }
    public static decimal Average(decimal current, int stock, decimal cost, int quantity) =>
        stock < 0 || quantity <= 0 || cost < 0 ? throw new ArgumentOutOfRangeException(nameof(quantity))
        : decimal.Round((current * stock + cost * quantity) / (stock + quantity), 6, MidpointRounding.AwayFromZero);
    public static bool WithinCredit(decimal limit, decimal exposure, decimal order) =>
        limit >= 0 && exposure >= 0 && order > 0 && exposure + order <= limit;
}
public sealed class JournalValidator : AbstractValidator<JournalEntryRequest>
{
    public JournalValidator()
    {
        RuleFor(x => x.ReferenceType).NotEmpty().MaximumLength(40);
        RuleFor(x => x.ReferenceId).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(400);
        RuleFor(x => x.Lines).NotNull().Must(lines => lines is { Count: >= 2 and <= 100 });
        RuleFor(x => x).Must(x => x.Lines is not null && x.Lines.All(l => l.AccountId > 0 &&
            l.Debit >= 0 && l.Credit >= 0 && (l.Debit == 0) != (l.Credit == 0) &&
            l.Debit == AccountingRules.Money(l.Debit) && l.Credit == AccountingRules.Money(l.Credit)) &&
            x.Lines.Sum(l => l.Debit) == x.Lines.Sum(l => l.Credit))
            .WithMessage("Journal lines must balance and each line must contain a debit or a credit.");
    }
}
public sealed class B2BValidator : AbstractValidator<B2BOrderRequest>
{
    public B2BValidator()
    {
        RuleFor(x => x.OrganizationId).GreaterThan(0);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(400);
        RuleFor(x => x.PlaceOfSupply).Matches("^[0-9]{2}$");
        RuleFor(x => x.Items).NotNull().Must(x => x is { Count: > 0 and <= 100 });
        RuleFor(x => x).Must(x => x.Items is not null && x.Items.All(l => l.ProductId > 0 && l.Quantity is > 0 and <= 10000)
            && x.Items.Select(l => l.ProductId).Distinct().Count() == x.Items.Count);
    }
}
