using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Razorpay.Api;
using UrbanMart.Application;

namespace UrbanMart.Infrastructure;

public sealed class SmtpEmailSender(IConfiguration config) : IEmailSender
{
    public async Task SendOtpAsync(string email, string otp, CancellationToken cancellationToken)
    {
        var host = config["Smtp:Host"] ?? throw new InvalidOperationException("SMTP is unavailable.");
        var sender = config["Smtp:From"] ?? throw new InvalidOperationException("SMTP sender is unavailable.");
        using var client = new SmtpClient(host, int.TryParse(config["Smtp:Port"], out var port) ? port : 587) { EnableSsl = true };
        if (config["Smtp:Username"] is { Length: > 0 } username)
            client.Credentials = new NetworkCredential(username, config["Smtp:Password"]);
        using var message = new MailMessage(sender, email, "UrbanMart sign-in code", $"Your code is {otp}. It expires in five minutes.");
        await client.SendMailAsync(message, cancellationToken);
    }
}

public sealed class RazorpayGateway(IConfiguration config) : IPaymentGateway
{
    public string PublicKey => config["Razorpay:KeyId"] ?? throw new InvalidOperationException("Payments are unavailable.");
    private string Secret => config["Razorpay:KeySecret"] ?? throw new InvalidOperationException("Payments are unavailable.");

    public async Task<string> CreateOrderAsync(long amount, string receipt, CancellationToken cancellationToken)
    {
        var client = new RazorpayClient(PublicKey, Secret);
        var order = await Task.Run(() => client.Order.Create(new Dictionary<string, object>
        {
            ["amount"] = amount,
            ["currency"] = "INR",
            ["receipt"] = receipt
        }), cancellationToken);
        return Convert.ToString(order["id"], CultureInfo.InvariantCulture)
            ?? throw new InvalidOperationException("Razorpay did not return an order ID.");
    }

    public async Task<bool> IsCapturedAsync(string orderId, string paymentId, long amount, CancellationToken cancellationToken)
    {
        var client = new RazorpayClient(PublicKey, Secret);
        var payment = await Task.Run(() => client.Payment.Fetch(paymentId), cancellationToken);
        return string.Equals((string)payment["order_id"], orderId, StringComparison.Ordinal)
            && string.Equals((string)payment["status"], "captured", StringComparison.Ordinal)
            && string.Equals((string)payment["currency"], "INR", StringComparison.Ordinal)
            && (long)payment["amount"] == amount;
    }

    public bool VerifySignature(VerifyPaymentRequest request)
    {
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret),
            Encoding.UTF8.GetBytes(request.RazorpayOrderId + "|" + request.RazorpayPaymentId));
        try
        {
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(request.RazorpaySignature));
        }
        catch (FormatException) { return false; }
    }
}
