SET NOCOUNT ON;

IF DB_NAME() <> N'ECommerceDB'
  THROW 51020, 'Development seed is restricted to ECommerceDB. Review DB_NAME() before continuing.', 1;

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
  THROW 51021, 'Products table is missing. Apply the schema migration first.', 1;

INSERT INTO dbo.Products (SKU, Name, Description, Price, Stock, ImageUrl)
SELECT seed.SKU, seed.Name, seed.Description, seed.Price, seed.Stock, seed.ImageUrl
FROM (VALUES
  (N'DEV-HOME-001', N'Sample Desk Lamp', N'Development-only sample product.', CAST(799.00 AS DECIMAL(18,2)), 20, CAST(NULL AS NVARCHAR(2048))),
  (N'DEV-HOME-002', N'Sample Storage Box', N'Development-only sample product.', CAST(349.00 AS DECIMAL(18,2)), 35, CAST(NULL AS NVARCHAR(2048))),
  (N'DEV-TECH-001', N'Sample Wireless Mouse', N'Development-only sample product.', CAST(999.00 AS DECIMAL(18,2)), 15, CAST(NULL AS NVARCHAR(2048)))
) AS seed(SKU, Name, Description, Price, Stock, ImageUrl)
WHERE NOT EXISTS (
  SELECT 1 FROM dbo.Products AS product WHERE product.SKU = seed.SKU
);
