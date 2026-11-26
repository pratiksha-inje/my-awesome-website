using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UrbanMart.Api;
using UrbanMart.Application;
using UrbanMart.Domain;
using UrbanMart.Infrastructure;
using Xunit;

namespace UrbanMart.Tests;

public sealed class AccountingTests
{
    [Theory]
    [InlineData(100, 18, false, 9, 9, 0)]
    [InlineData(100, 18, true, 0, 0, 18)]
    public void GstSplitsByPlaceOfSupply(decimal net, decimal rate, bool interstate, decimal cgst, decimal sgst, decimal igst)
    {
        var tax = AccountingRules.Tax(net, rate, interstate);
        Assert.Equal(cgst, tax.CGST);
        Assert.Equal(sgst, tax.SGST);
        Assert.Equal(igst, tax.IGST);
        Assert.Equal(118m, tax.Total);
    }

    [Fact]
    public void CreditAndAverageCostRespectBoundaries()
    {
        Assert.True(AccountingRules.WithinCredit(1000, 400, 600));
        Assert.False(AccountingRules.WithinCredit(1000, 400, 601));
        Assert.Equal(15m, AccountingRules.Average(10, 5, 20, 5));
        Assert.Equal(18m, AccountingRules.Tax(118, 18, false, true).CGST * 2);
    }

    [Fact]
    public void UnbalancedJournalIsRejected()
    {
        var request = new JournalEntryRequest(DateTimeOffset.UtcNow, "Test", "1", "Test",
            [new(1, 100, 0), new(7, 0, 99)]);
        Assert.False(new JournalValidator().Validate(request).IsValid);
    }

    [Fact]
    public async Task B2BCreatesInvoiceAndBalancedJournalAndRejectsExcessCredit()
    {
        using var factory = new ErpFixture();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StoreDb>();
        var unique = Guid.NewGuid().ToString("N");
        var user = new User { Email = unique + "@example.invalid", IsVerified = true,
            Roles = "Buyer,AccountingAdmin", CreatedAt = DateTimeOffset.UtcNow };
        var list = new PriceList { Name = "Test " + unique, IsActive = true };
        var product = new Product { Name = "Test product " + unique, CategoryId = 1, Price = 118, TaxRate = 18, HSNCode = "6912" };
        db.AddRange(user, list, product);
        await db.SaveChangesAsync();
        var organization = new BuyerOrganization { Name = unique, PriceListId = list.Id, CreditLimit = 150,
            PaymentTermsDays = 30, IsActive = true };
        db.Add(organization);
        await db.SaveChangesAsync();
        db.AddRange(new BuyerUser { OrganizationId = organization.Id, Email = user.Email, Role = "Buyer", IsActive = true },
            new PriceListItem { PriceListId = list.Id, ProductId = product.Id, ContractPrice = 100, MinimumQuantity = 1, PackSize = 1 });
        await db.SaveChangesAsync();
        await scope.ServiceProvider.GetRequiredService<AccountingService>()
            .ReceiveAsync(new StockReceipt(product.Id, 10, 50, 18, unique), default);
        var token = scope.ServiceProvider.GetRequiredService<TokenService>().Issue(user, DateTimeOffset.UtcNow);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var request = new B2BOrderRequest(organization.Id, "1 Test Street", "36", [new(product.Id, 1)], Guid.NewGuid());
        var response = await client.PostAsJsonAsync("/api/b2b/orders", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<CreatedOrder>();
        Assert.NotNull(order);
        var replay = await client.PostAsJsonAsync("/api/b2b/orders", request);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.Equal(order.Id, (await replay.Content.ReadFromJsonAsync<CreatedOrder>())!.Id);
        Assert.Equal(118, order.TotalAmount);
        Assert.Equal("Invoiced", order.Status);
        db.ChangeTracker.Clear();
        var invoice = await db.Set<ARInvoice>().SingleAsync(x => x.SalesOrderId == order.Id);
        Assert.Equal(invoice.InvoiceDate.AddDays(30), invoice.DueDate);
        var journal = await db.Set<JournalEntry>().Include(x => x.Lines)
            .SingleAsync(x => x.ReferenceType == "B2B" && x.ReferenceId == order.Id.ToString());
        Assert.True(journal.Posted);
        Assert.Equal(journal.Lines.Sum(x => x.Debit), journal.Lines.Sum(x => x.Credit));
        Assert.Equal(50, journal.Lines.Single(x => x.AccountId == 8).Debit);
        var credit = await client.GetFromJsonAsync<CreditView>($"/api/b2b/credit-status/{organization.Id}");
        Assert.Equal(118, credit!.CreditExposure);
        Assert.Equal(32, credit.AvailableCredit);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/b2b/orders", request with { RequestId = Guid.NewGuid() })).StatusCode);
        Assert.Single(await db.Set<SalesOrder>().Where(x => x.OrganizationId == organization.Id).ToListAsync());
        Assert.Equal(9, await db.Products.Where(x => x.Id == product.Id).Select(x => x.Stock).SingleAsync());

        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE JournalLines SET Debit = Debit + 1 WHERE Id = {journal.Lines.First().Id}"));
        var trial = await client.GetFromJsonAsync<TrialBalance>("/api/accounting/trial-balance?from=1970-01-01T00:00:00Z&to=2100-01-01T00:00:00Z");
        Assert.Equal(trial!.Debits, trial.Credits);
        var receipt = await client.PostAsJsonAsync("/api/accounting/invoice-receipts",
            new InvoiceReceiptRequest(invoice.Id, 50, unique));
        receipt.EnsureSuccessStatusCode();
        credit = await client.GetFromJsonAsync<CreditView>($"/api/b2b/credit-status/{organization.Id}");
        Assert.Equal(68, credit!.CreditExposure);
        var overpayment = await client.PostAsJsonAsync("/api/accounting/invoice-receipts",
            new InvoiceReceiptRequest(invoice.Id, 1000, unique + "-excess"));
        Assert.Equal(HttpStatusCode.BadRequest, overpayment.StatusCode);
    }

    private sealed record CreatedOrder(int Id, string Status, decimal TotalAmount);
    private sealed class ErpFixture : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Store", Environment.GetEnvironmentVariable("URBANMART_TEST_SQL")
                ?? throw new InvalidOperationException("Set URBANMART_TEST_SQL."));
        }
    }
}
