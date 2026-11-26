namespace UrbanMart.Domain;

public sealed class BuyerOrganization
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal CreditLimit { get; set; }
    public int PaymentTermsDays { get; set; }
    public int PriceListId { get; set; }
    public bool IsActive { get; set; }
}
public sealed class BuyerUser
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string Email { get; set; } = "";
    public string Role { get; set; } = "Buyer";
    public bool IsActive { get; set; }
}
public sealed class PriceList
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
}
public sealed class PriceListItem
{
    public int Id { get; set; }
    public int PriceListId { get; set; }
    public int ProductId { get; set; }
    public decimal ContractPrice { get; set; }
    public int MinimumQuantity { get; set; } = 1;
    public int PackSize { get; set; } = 1;
}
public sealed class SalesOrder
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int BuyerUserId { get; set; }
    public Guid? RequestId { get; set; }
    public string RequestHash { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public int PaymentTermsDays { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string Address { get; set; } = "";
    public string PlaceOfSupply { get; set; } = "";
    public List<SalesOrderItem> Items { get; set; } = [];
}
public sealed class SalesOrderItem
{
    public int Id { get; set; }
    public int SalesOrderId { get; set; }
    public int ProductId { get; set; }
    public int Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public string HSNCode { get; set; } = "";
    public decimal CGST { get; set; }
    public decimal SGST { get; set; }
    public decimal IGST { get; set; }
}
public sealed class ARInvoice
{
    public int Id { get; set; }
    public int SalesOrderId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public DateTimeOffset InvoiceDate { get; set; }
    public DateTimeOffset DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal AmountPaid { get; set; }
    public string Status { get; set; } = "Open";
}
public sealed class Account
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}
public sealed class JournalEntry
{
    public int Id { get; set; }
    public DateTimeOffset EntryDate { get; set; }
    public string ReferenceType { get; set; } = "";
    public string ReferenceId { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Posted { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<JournalLine> Lines { get; set; } = [];
}
public sealed class JournalLine
{
    public int Id { get; set; }
    public int JournalEntryId { get; set; }
    public int AccountId { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? TaxCode { get; set; }
}
public sealed class TaxCode
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public decimal Rate { get; set; }
    public string Type { get; set; } = "";
}
public sealed class ProductAverageCost
{
    public int ProductId { get; set; }
    public decimal AverageCost { get; set; }
    public DateTimeOffset LastUpdated { get; set; }
}
public sealed class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string MovementType { get; set; } = "";
    public int Qty { get; set; }
    public decimal UnitCost { get; set; }
    public string ReferenceType { get; set; } = "";
    public string ReferenceId { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
