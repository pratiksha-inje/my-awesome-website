using Microsoft.EntityFrameworkCore;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public static class ErpModel
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<BuyerOrganization>().ToTable("BuyerOrganizations");
        model.Entity<BuyerUser>().ToTable("BuyerUsers");
        model.Entity<PriceList>().ToTable("PriceLists");
        model.Entity<PriceListItem>().ToTable("PriceListItems");
        model.Entity<SalesOrder>().ToTable("SalesOrders");
        model.Entity<SalesOrderItem>().ToTable("SalesOrderItems");
        model.Entity<ARInvoice>().ToTable("ARInvoices");
        model.Entity<JournalEntry>().ToTable("JournalEntries");
        model.Entity<JournalLine>().ToTable("JournalLines");
        model.Entity<TaxCode>().ToTable("TaxCodes");
        model.Entity<StockMovement>().ToTable("StockMovements");
        model.Entity<BuyerOrganization>().HasOne<PriceList>().WithMany().HasForeignKey(x => x.PriceListId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<BuyerOrganization>().ToTable(t => t.HasCheckConstraint("CK_BuyerOrganization_CreditTerms", "[CreditLimit] >= 0 AND [PaymentTermsDays] BETWEEN 0 AND 365"));
        model.Entity<BuyerUser>().HasOne<BuyerOrganization>().WithMany().HasForeignKey(x => x.OrganizationId);
        model.Entity<BuyerUser>().HasIndex(x => new { x.OrganizationId, x.Email }).IsUnique();
        model.Entity<PriceListItem>().HasIndex(x => new { x.PriceListId, x.ProductId }).IsUnique();
        model.Entity<PriceListItem>().HasOne<PriceList>().WithMany().HasForeignKey(x => x.PriceListId);
        model.Entity<PriceListItem>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<PriceListItem>().ToTable(t => t.HasCheckConstraint("CK_PriceListItem_PricePack", "[ContractPrice] > 0 AND [MinimumQuantity] > 0 AND [PackSize] > 0"));
        model.Entity<SalesOrder>().HasOne<BuyerOrganization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SalesOrder>().HasOne<BuyerUser>().WithMany().HasForeignKey(x => x.BuyerUserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<SalesOrder>().HasIndex(x => new { x.OrganizationId, x.RequestId }).IsUnique().HasFilter("[RequestId] IS NOT NULL");
        model.Entity<SalesOrderItem>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ARInvoice>().HasOne<SalesOrder>().WithOne().HasForeignKey<ARInvoice>(x => x.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ARInvoice>().HasIndex(x => x.InvoiceNumber).IsUnique();
        model.Entity<ARInvoice>().ToTable(t => t.HasCheckConstraint("CK_ARInvoice_Amounts", "[TotalAmount] > 0 AND [AmountPaid] >= 0 AND [AmountPaid] <= [TotalAmount]"));
        model.Entity<Account>().ToTable("ChartOfAccounts").HasIndex(x => x.Code).IsUnique();
        model.Entity<Account>().HasOne<Account>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<JournalEntry>().HasIndex(x => new { x.ReferenceType, x.ReferenceId }).IsUnique();
        model.Entity<JournalEntry>().ToTable(t => { t.HasTrigger("TR_JournalEntries_Balanced"); t.UseSqlOutputClause(false); });
        model.Entity<JournalLine>().HasOne<Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<JournalLine>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_JournalLines_OneSide", "([Debit] > 0 AND [Credit] = 0) OR ([Credit] > 0 AND [Debit] = 0)");
            t.HasTrigger("TR_JournalLines_Immutable");
            t.UseSqlOutputClause(false);
        });
        model.Entity<ProductAverageCost>().HasKey(x => x.ProductId);
        model.Entity<ProductAverageCost>().HasOne<Product>().WithOne().HasForeignKey<ProductAverageCost>(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ProductAverageCost>().Property(x => x.AverageCost).HasPrecision(18, 6);
        model.Entity<StockMovement>().HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<StockMovement>().HasIndex(x => new { x.ReferenceType, x.ReferenceId, x.ProductId }).IsUnique();
        model.Entity<TaxCode>().HasIndex(x => x.Code).IsUnique();

        foreach (var type in new[] { typeof(BuyerOrganization), typeof(PriceList), typeof(PriceListItem), typeof(BuyerUser),
            typeof(SalesOrder), typeof(SalesOrderItem), typeof(ARInvoice), typeof(Account), typeof(JournalEntry),
            typeof(JournalLine), typeof(TaxCode), typeof(StockMovement) })
        {
            foreach (var property in model.Entity(type).Metadata.GetProperties())
            {
                if (property.ClrType == typeof(decimal)) property.SetPrecision(18);
                if (property.ClrType == typeof(decimal)) property.SetScale(2);
                if (property.ClrType == typeof(string)) property.SetMaxLength(property.Name is "Address" or "Description" ? 400 : 120);
            }
        }
        model.Entity<StockMovement>().Property(x => x.UnitCost).HasPrecision(18, 6);
        model.Entity<Product>().Property(x => x.TaxRate).HasPrecision(5, 2);
        model.Entity<Product>().Property(x => x.HSNCode).HasMaxLength(8);
        foreach (var property in new[] { nameof(OrderItem.TaxRate), nameof(OrderItem.CGST), nameof(OrderItem.SGST), nameof(OrderItem.IGST) })
            model.Entity<OrderItem>().Property<decimal>(property).HasPrecision(18, 2);
        model.Entity<OrderItem>().Property(x => x.HSNCode).HasMaxLength(8);

        model.Entity<Account>().HasData(
            new Account { Id = 1, Code = "1000", Name = "Cash / Razorpay Clearing", Type = "Asset" },
            new Account { Id = 2, Code = "1100", Name = "Accounts Receivable", Type = "Asset" },
            new Account { Id = 3, Code = "1200", Name = "Inventory", Type = "Asset" },
            new Account { Id = 4, Code = "2000", Name = "Accounts Payable", Type = "Liability" },
            new Account { Id = 5, Code = "2100", Name = "GST Output Payable", Type = "Liability" },
            new Account { Id = 6, Code = "2200", Name = "GST Input Credit", Type = "Asset" },
            new Account { Id = 7, Code = "4000", Name = "Sales Revenue", Type = "Revenue" },
            new Account { Id = 8, Code = "5000", Name = "Cost of Goods Sold", Type = "Expense" },
            new Account { Id = 9, Code = "5100", Name = "Payment Gateway Fees", Type = "Expense" },
            new Account { Id = 10, Code = "3000", Name = "Opening Equity", Type = "Equity" });
        model.Entity<TaxCode>().HasData(
            new TaxCode { Id = 1, Code = "CGST9", Rate = 9, Type = "CGST" },
            new TaxCode { Id = 2, Code = "SGST9", Rate = 9, Type = "SGST" },
            new TaxCode { Id = 3, Code = "IGST18", Rate = 18, Type = "IGST" });
    }
}
