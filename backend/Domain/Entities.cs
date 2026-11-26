namespace UrbanMart.Domain;

public sealed class User
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string Roles { get; set; } = "";
    public bool IsVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class OtpCode
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    public byte[] CodeHash { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Consumed { get; set; }
    public byte[] Version { get; set; } = [];
}

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
}

public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public decimal TaxRate { get; set; }
    public string HSNCode { get; set; } = "";
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}

public sealed class Cart
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public List<CartItem> Items { get; set; } = [];
}

public sealed class CartItem
{
    public int CartId { get; set; }
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public Product Product { get; set; } = null!;
}

public sealed class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string? RazorpayOrderId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string Recipient { get; set; } = "";
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string PlaceOfSupply { get; set; } = "";
    public List<OrderItem> Items { get; set; } = [];
}

public sealed class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Qty { get; set; }
    public decimal TaxRate { get; set; }
    public string HSNCode { get; set; } = "";
    public decimal CGST { get; set; }
    public decimal SGST { get; set; }
    public decimal IGST { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string RazorpayOrderId { get; set; } = "";
    public string RazorpayPaymentId { get; set; } = "";
    public string Signature { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
