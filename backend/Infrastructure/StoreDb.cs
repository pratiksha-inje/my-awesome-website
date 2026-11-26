using Microsoft.EntityFrameworkCore;
using UrbanMart.Domain;

namespace UrbanMart.Infrastructure;

public sealed class StoreDb(DbContextOptions<StoreDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        ErpModel.Configure(model);
        model.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Home & living", Slug = "home-living" },
            new Category { Id = 2, Name = "Everyday essentials", Slug = "essentials" });
        model.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Ceramic coffee mug", Description = "A glazed stoneware mug for coffee or tea.", Price = 349m, Stock = 30, CategoryId = 1, ImageUrl = "/assets/products/ceramic-mug.png" },
            new Product { Id = 2, Name = "Cotton tote bag", Description = "A reusable cotton carry bag with wide handles.", Price = 299m, Stock = 45, CategoryId = 2, ImageUrl = "/assets/products/cotton-tote.png" },
            new Product { Id = 3, Name = "Steel water bottle", Description = "A 750 ml stainless steel refillable bottle.", Price = 649m, Stock = 25, CategoryId = 2, ImageUrl = "/assets/products/steel-bottle.png" });

        model.Entity<User>(users =>
        {
            users.Property(x => x.Email).HasMaxLength(254);
            users.HasIndex(x => x.Email).IsUnique();
        });
        model.Entity<OtpCode>(codes =>
        {
            codes.Property(x => x.Email).HasMaxLength(254);
            codes.Property(x => x.CodeHash).HasMaxLength(32);
            codes.Property(x => x.Version).IsRowVersion();
            codes.HasIndex(x => new { x.Email, x.CreatedAt });
            codes.ToTable(t => t.HasCheckConstraint("CK_OtpCodes_Attempts", "[Attempts] BETWEEN 0 AND 5"));
        });
        model.Entity<Category>(categories =>
        {
            categories.Property(x => x.Name).HasMaxLength(120);
            categories.Property(x => x.Slug).HasMaxLength(100);
            categories.HasIndex(x => x.Slug).IsUnique();
        });
        model.Entity<Product>(products =>
        {
            products.Property(x => x.Name).HasMaxLength(160);
            products.Property(x => x.Price).HasPrecision(18, 2);
            products.HasOne(x => x.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
            products.ToTable(t => t.HasCheckConstraint("CK_Products_PriceStock", "[Price] > 0 AND [Stock] >= 0"));
        });
        model.Entity<Cart>(carts =>
        {
            carts.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
            carts.HasIndex(x => x.UserId).IsUnique();
        });
        model.Entity<CartItem>(items =>
        {
            items.HasKey(x => new { x.CartId, x.ProductId });
            items.ToTable(t => t.HasCheckConstraint("CK_CartItems_Qty", "[Qty] BETWEEN 1 AND 99"));
        });
        model.Entity<Order>(orders =>
        {
            orders.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            orders.Property(x => x.RazorpayOrderId).HasMaxLength(80);
            orders.Property(x => x.Status).HasMaxLength(24);
            orders.Property(x => x.Recipient).HasMaxLength(120);
            orders.Property(x => x.Address).HasMaxLength(400);
            orders.Property(x => x.City).HasMaxLength(120);
            orders.Property(x => x.PostalCode).HasMaxLength(6);
            orders.Property(x => x.TotalAmount).HasPrecision(18, 2);
            orders.HasIndex(x => new { x.UserId, x.CreatedAt });
            orders.HasIndex(x => x.RazorpayOrderId).IsUnique();
        });
        model.Entity<OrderItem>(items =>
        {
            items.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            items.Property(x => x.ProductName).HasMaxLength(160);
            items.Property(x => x.UnitPrice).HasPrecision(18, 2);
            items.ToTable(t => t.HasCheckConstraint("CK_OrderItems_Qty", "[Qty] BETWEEN 1 AND 99"));
        });
        model.Entity<Payment>(payments =>
        {
            payments.HasOne<Order>().WithOne().HasForeignKey<Payment>(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            payments.Property(x => x.RazorpayOrderId).HasMaxLength(80);
            payments.Property(x => x.RazorpayPaymentId).HasMaxLength(80);
            payments.Property(x => x.Signature).HasMaxLength(64);
            payments.Property(x => x.Status).HasMaxLength(24);
            payments.Property(x => x.Amount).HasPrecision(18, 2);
            payments.HasIndex(x => x.RazorpayPaymentId).IsUnique();
        });
    }
}
