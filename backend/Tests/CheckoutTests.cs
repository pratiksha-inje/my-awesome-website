using Microsoft.EntityFrameworkCore;
using UrbanMart.Domain;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UrbanMart.Application;
using UrbanMart.Infrastructure;
using Xunit;

namespace UrbanMart.Tests;

public sealed class CheckoutTests
{
    private const string SigningSecret = "fixture-not-a-real-provider-secret";

    [Fact]
    public void PaymentSignatureMustMatchOrderAndPayment()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Razorpay:KeySecret"] = SigningSecret
        }).Build();
        var gateway = new RazorpayGateway(config);
        var signature = Sign("order_example", "pay_example");
        Assert.True(gateway.VerifySignature(new("order_example", "pay_example", signature)));
        Assert.False(gateway.VerifySignature(new("order_tampered", "pay_example", signature)));
        Assert.False(gateway.VerifySignature(new("order_example", "pay_example", "not-hex")));
    }

    [Fact]
    public async Task UnreachableDatabaseReportsServiceUnavailable()
    {
        using var factory = new StoreFixture("Server=127.0.0.1,1;Database=unavailable;Connect Timeout=1;Integrated Security=True;TrustServerCertificate=True");
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/ready")).StatusCode);
    }

    [Fact]
    public async Task CheckoutPersistsCapturedPaymentAndRejectsReplayAcrossUsers()
    {
        var connection = Environment.GetEnvironmentVariable("URBANMART_TEST_SQL")
            ?? throw new InvalidOperationException("Set URBANMART_TEST_SQL to a migrated disposable SQL Server database.");
        using var factory = new StoreFixture(connection);
        using var client = factory.CreateClient();
        var ready = await client.GetFromJsonAsync<ReadyResponse>("/api/ready");
        Assert.Equal(new ReadyResponse("Ready", "Connected"), ready);
        var page = await client.GetFromJsonAsync<Page<ProductView>>("/api/products?page=1&pageSize=2&sort=price-desc");
        Assert.NotNull(page);
        Assert.InRange(page.Items.Count, 1, 2);

        var email = "store-test-" + Guid.NewGuid().ToString("N") + "@example.invalid";
        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync("/api/auth/otp/send", new EmailRequest(email))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/auth/otp/send", new EmailRequest(email))).StatusCode);
        var code = factory.Email.LastCode!;
        var incorrect = code == "000000" ? "111111" : "000000";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/otp/verify", new VerifyOtpRequest(email, incorrect))).StatusCode);
        var verify = await client.PostAsJsonAsync("/api/auth/otp/verify", new VerifyOtpRequest(email, code));
        verify.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/otp/verify", new VerifyOtpRequest(email, code))).StatusCode);
        var token = await verify.Content.ReadFromJsonAsync<TokenView>();
        Assert.NotNull(token);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        var product = page.Items.First(x => x.Stock > 0);
        var cart = await client.PostAsJsonAsync("/api/cart/items", new CartItemRequest(product.Id, 1));
        cart.EnsureSuccessStatusCode();
        Assert.Equal(product.Price, (await cart.Content.ReadFromJsonAsync<CartView>())!.Subtotal);
        var orderResponse = await client.PostAsJsonAsync("/api/payments/create-order",
            new AddressRequest("Test Recipient", "1 Test Street", "Hyderabad", "500001"));
        orderResponse.EnsureSuccessStatusCode();
        var paymentOrder = await orderResponse.Content.ReadFromJsonAsync<PaymentOrder>();
        Assert.NotNull(paymentOrder);
        Assert.Equal((long)(product.Price * 100m), paymentOrder.Amount);
        var paymentId = "pay_" + Guid.NewGuid().ToString("N");
        var proof = new VerifyPaymentRequest(paymentOrder.OrderId, paymentId, Sign(paymentOrder.OrderId, paymentId));
        var unsigned = await client.PostAsJsonAsync("/api/payments/verify", proof with { RazorpaySignature = new string('0', 64) });
        Assert.Equal(HttpStatusCode.BadRequest, unsigned.StatusCode);
        var paid = await client.PostAsJsonAsync("/api/payments/verify", proof);
        paid.EnsureSuccessStatusCode();
        var order = await paid.Content.ReadFromJsonAsync<OrderView>();
        Assert.NotNull(order);
        Assert.Equal("Paid", order.Status);
        Assert.Equal(product.Price, order.TotalAmount);
        using (var scope = factory.Services.CreateScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<StoreDb>();
            var journal = await store.Set<JournalEntry>().Include(x => x.Lines).SingleAsync(
                x => x.ReferenceType == "B2C" && x.ReferenceId == order.Id.ToString());
            Assert.True(journal.Posted);
            Assert.Equal(journal.Lines.Sum(x => x.Debit), journal.Lines.Sum(x => x.Credit));
            Assert.Equal(product.Price, journal.Lines.Single(x => x.AccountId == 1).Debit);
            Assert.Contains(journal.Lines, x => x.AccountId == 8 && x.Debit > 0);
        }
        var replay = await client.PostAsJsonAsync("/api/payments/verify", proof);
        replay.EnsureSuccessStatusCode();
        Assert.Equal(order.Id, (await replay.Content.ReadFromJsonAsync<OrderView>())!.Id);
        Assert.Single((await client.GetFromJsonAsync<OrderView[]>("/api/orders"))!);
        Assert.Empty((await client.GetFromJsonAsync<CartView>("/api/cart"))!.Items);

        var otherEmail = "store-test-" + Guid.NewGuid().ToString("N") + "@example.invalid";
        var sendOther = await client.PostAsJsonAsync("/api/auth/otp/send", new EmailRequest(otherEmail));
        sendOther.EnsureSuccessStatusCode();
        var verifyOther = await client.PostAsJsonAsync("/api/auth/otp/verify", new VerifyOtpRequest(otherEmail, factory.Email.LastCode!));
        verifyOther.EnsureSuccessStatusCode();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await verifyOther.Content.ReadFromJsonAsync<TokenView>())!.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/orders/{order.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/payments/verify", proof)).StatusCode);
    }

    private static string Sign(string order, string payment) => Convert.ToHexString(HMACSHA256.HashData(
        Encoding.UTF8.GetBytes(SigningSecret), Encoding.UTF8.GetBytes($"{order}|{payment}")));

    private sealed record ReadyResponse(string Status, string Db);

    private sealed class StoreFixture(string connection) : WebApplicationFactory<Program>
    {
        public CapturingEmail Email { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Store", connection);
            builder.UseSetting("Otp:HashKey", "test-only-otp-key-longer-than-32-bytes");
            builder.UseSetting("Razorpay:KeySecret", SigningSecret);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(Email);
                services.RemoveAll<IPaymentGateway>();
                services.AddScoped<IPaymentGateway, SimulatedGateway>();
            });
        }
    }

    private sealed class CapturingEmail : IEmailSender
    {
        public string? LastCode { get; private set; }
        public Task SendOtpAsync(string email, string otp, CancellationToken ct)
        {
            LastCode = otp;
            return Task.CompletedTask;
        }
    }

    private sealed class SimulatedGateway(IConfiguration config) : IPaymentGateway
    {
        public string PublicKey => "rzp_test_fixture";
        public Task<string> CreateOrderAsync(long amount, string receipt, CancellationToken ct) => Task.FromResult("order_" + receipt);
        public Task<bool> IsCapturedAsync(string orderId, string paymentId, long amount, CancellationToken ct) => Task.FromResult(true);
        public bool VerifySignature(VerifyPaymentRequest request) => new RazorpayGateway(config).VerifySignature(request);
    }
}
