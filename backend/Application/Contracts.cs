using FluentValidation;

namespace UrbanMart.Application;

public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int Total);
public sealed record ProductView(int Id, string Name, string Description, decimal Price, int Stock, string? ImageUrl, string Category);
public sealed record CategoryView(string Name, string Slug);
public sealed record CartLine(int Id, string Name, int Quantity, decimal Price, int Stock);
public sealed record CartView(IReadOnlyList<CartLine> Items, decimal Subtotal);
public sealed record EmailRequest(string Email);
public sealed record VerifyOtpRequest(string Email, string Otp);
public sealed record TokenView(string Token, string Email);
public sealed record CartItemRequest(int ProductId, int Quantity);
public sealed record AddressRequest(string Recipient, string Address, string City, string PostalCode, string? PlaceOfSupply = null);
public sealed record PaymentOrder(string OrderId, long Amount, string Currency, string KeyId);
public sealed record VerifyPaymentRequest(string RazorpayOrderId, string RazorpayPaymentId, string RazorpaySignature);
public sealed record OrderLine(int ProductId, string Name, int Quantity, decimal UnitPrice);
public sealed record OrderView(int Id, decimal TotalAmount, string Status, DateTimeOffset CreatedAt, IReadOnlyList<OrderLine> Items);

public interface IEmailSender
{
    Task SendOtpAsync(string email, string otp, CancellationToken cancellationToken);
}

public interface IPaymentGateway
{
    string PublicKey { get; }
    Task<string> CreateOrderAsync(long amount, string receipt, CancellationToken cancellationToken);
    Task<bool> IsCapturedAsync(string orderId, string paymentId, long amount, CancellationToken cancellationToken);
    bool VerifySignature(VerifyPaymentRequest request);
}

public sealed class EmailValidator : AbstractValidator<EmailRequest>
{
    public EmailValidator() => RuleFor(x => x.Email).NotEmpty().MaximumLength(254).EmailAddress();
}

public sealed class OtpValidator : AbstractValidator<VerifyOtpRequest>
{
    public OtpValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254).EmailAddress();
        RuleFor(x => x.Otp).NotEmpty().Matches("^[0-9]{6}$");
    }
}

public sealed class CartItemValidator : AbstractValidator<CartItemRequest>
{
    public CartItemValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.Quantity).InclusiveBetween(0, 99);
    }
}

public sealed class AddressValidator : AbstractValidator<AddressRequest>
{
    public AddressValidator()
    {
        RuleFor(x => x.Recipient).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(400);
        RuleFor(x => x.City).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PlaceOfSupply).Matches("^[0-9]{2}$").When(x => x.PlaceOfSupply is not null);
        RuleFor(x => x.PostalCode).NotEmpty().Matches("^[0-9]{6}$");
    }
}

public sealed class PaymentValidator : AbstractValidator<VerifyPaymentRequest>
{
    public PaymentValidator()
    {
        RuleFor(x => x.RazorpayOrderId).NotEmpty().MaximumLength(80).Matches("^order_[a-zA-Z0-9]+$");
        RuleFor(x => x.RazorpayPaymentId).NotEmpty().MaximumLength(80).Matches("^pay_[a-zA-Z0-9]+$");
        RuleFor(x => x.RazorpaySignature).NotEmpty().Matches("^[a-fA-F0-9]{64}$");
    }
}
