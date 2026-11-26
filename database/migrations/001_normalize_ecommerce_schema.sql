SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.SchemaMigrations', N'U') IS NULL
BEGIN
  CREATE TABLE dbo.SchemaMigrations (
    Version NVARCHAR(100) NOT NULL CONSTRAINT PK_SchemaMigrations PRIMARY KEY,
    AppliedAt DATETIME2(0) NOT NULL CONSTRAINT DF_SchemaMigrations_AppliedAt DEFAULT SYSUTCDATETIME()
  );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaMigrations WHERE Version = N'001_normalize_ecommerce_schema')
BEGIN
  BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
    BEGIN
      CREATE TABLE dbo.Users (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Email NVARCHAR(255) NOT NULL,
        IsVerified BIT NOT NULL CONSTRAINT DF_Users_IsVerified DEFAULT 0,
        CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedDate DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_Users_Email UNIQUE (Email)
      );
    END;

    IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    BEGIN
      CREATE TABLE dbo.Orders (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
        UserEmail NVARCHAR(255) NOT NULL,
        RazorpayPaymentId NVARCHAR(255) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        Status NVARCHAR(50) NOT NULL,
        CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Orders_CreatedDate DEFAULT SYSUTCDATETIME()
      );
    END;

    IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL
    BEGIN
      CREATE TABLE dbo.Payments (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
        OrderId INT NULL,
        UserEmail NVARCHAR(255) NOT NULL,
        RazorpayPaymentId NVARCHAR(255) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        Status NVARCHAR(50) NOT NULL,
        CreatedDate DATETIME2(0) NOT NULL CONSTRAINT DF_Payments_CreatedDate DEFAULT SYSUTCDATETIME()
      );
    END;

    IF COL_LENGTH(N'dbo.Orders', N'UserId') IS NULL
      ALTER TABLE dbo.Orders ADD UserId INT NULL;

    INSERT INTO dbo.Users (Email, IsVerified)
    SELECT DISTINCT LTRIM(RTRIM(o.UserEmail)), 0
    FROM dbo.Orders AS o
    WHERE NULLIF(LTRIM(RTRIM(o.UserEmail)), N'') IS NOT NULL
      AND NOT EXISTS (
        SELECT 1 FROM dbo.Users AS u
        WHERE LTRIM(RTRIM(u.Email)) = LTRIM(RTRIM(o.UserEmail))
      );

    INSERT INTO dbo.Users (Email, IsVerified)
    SELECT DISTINCT LTRIM(RTRIM(p.UserEmail)), 0
    FROM dbo.Payments AS p
    WHERE NULLIF(LTRIM(RTRIM(p.UserEmail)), N'') IS NOT NULL
      AND NOT EXISTS (
        SELECT 1 FROM dbo.Users AS u
        WHERE LTRIM(RTRIM(u.Email)) = LTRIM(RTRIM(p.UserEmail))
      );

    UPDATE o
    SET UserId = u.Id
    FROM dbo.Orders AS o
    INNER JOIN dbo.Users AS u
      ON LTRIM(RTRIM(u.Email)) = LTRIM(RTRIM(o.UserEmail))
    WHERE o.UserId IS NULL;

    IF EXISTS (SELECT 1 FROM dbo.Orders WHERE UserId IS NULL)
      THROW 51001, 'Migration stopped: one or more orders cannot be linked to a user.', 1;

    IF EXISTS (
      SELECT 1 FROM dbo.Orders
      WHERE NULLIF(LTRIM(RTRIM(RazorpayPaymentId)), N'') IS NULL
    )
      THROW 51007, 'Migration stopped: Orders contains a blank Razorpay payment ID.', 1;

    IF EXISTS (
      SELECT 1 FROM dbo.Payments
      WHERE NULLIF(LTRIM(RTRIM(RazorpayPaymentId)), N'') IS NULL
    )
      THROW 51008, 'Migration stopped: Payments contains a blank Razorpay payment ID.', 1;

    IF EXISTS (
      SELECT RazorpayPaymentId FROM dbo.Orders
      GROUP BY RazorpayPaymentId HAVING COUNT(*) > 1
    )
      THROW 51002, 'Migration stopped: duplicate Razorpay IDs exist in Orders.', 1;

    IF EXISTS (
      SELECT RazorpayPaymentId FROM dbo.Payments
      GROUP BY RazorpayPaymentId HAVING COUNT(*) > 1
    )
      THROW 51003, 'Migration stopped: duplicate Razorpay IDs exist in Payments.', 1;

    IF EXISTS (
      SELECT 1
      FROM dbo.Payments AS p
      LEFT JOIN dbo.Orders AS o ON o.Id = p.OrderId
      WHERE p.OrderId IS NOT NULL AND o.Id IS NULL
    )
      THROW 51004, 'Migration stopped: Payments contains an invalid OrderId.', 1;

    IF EXISTS (
      SELECT 1
      FROM dbo.Payments AS p
      INNER JOIN dbo.Orders AS linkedOrder ON linkedOrder.Id = p.OrderId
      INNER JOIN dbo.Orders AS paymentOrder ON paymentOrder.RazorpayPaymentId = p.RazorpayPaymentId
      WHERE linkedOrder.Id <> paymentOrder.Id
    )
      THROW 51005, 'Migration stopped: a payment OrderId conflicts with its Razorpay ID.', 1;

    INSERT INTO dbo.Payments (OrderId, UserEmail, RazorpayPaymentId, Amount, Status, CreatedDate)
    SELECT o.Id, o.UserEmail, o.RazorpayPaymentId, o.Amount, o.Status, o.CreatedDate
    FROM dbo.Orders AS o
    WHERE NOT EXISTS (
      SELECT 1 FROM dbo.Payments AS p WHERE p.RazorpayPaymentId = o.RazorpayPaymentId
    );

    UPDATE p
    SET OrderId = o.Id
    FROM dbo.Payments AS p
    INNER JOIN dbo.Orders AS o ON o.RazorpayPaymentId = p.RazorpayPaymentId
    WHERE p.OrderId IS NULL;

    IF EXISTS (SELECT 1 FROM dbo.Payments WHERE OrderId IS NULL)
      THROW 51006, 'Migration stopped: one or more payments cannot be linked to an order.', 1;

    IF COL_LENGTH(N'dbo.Orders', N'UserId') IS NOT NULL
      ALTER TABLE dbo.Orders ALTER COLUMN UserId INT NOT NULL;

    IF EXISTS (
      SELECT 1 FROM sys.foreign_keys
      WHERE name = N'FK_Orders_Users_UserId' AND parent_object_id = OBJECT_ID(N'dbo.Orders')
    )
      ALTER TABLE dbo.Orders DROP CONSTRAINT FK_Orders_Users_UserId;

    ALTER TABLE dbo.Orders WITH CHECK
      ADD CONSTRAINT FK_Orders_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id);

    IF COL_LENGTH(N'dbo.Payments', N'OrderId') IS NULL
      ALTER TABLE dbo.Payments ADD OrderId INT NULL;

    ALTER TABLE dbo.Payments ALTER COLUMN OrderId INT NOT NULL;

    IF EXISTS (
      SELECT 1 FROM sys.foreign_keys
      WHERE name = N'FK_Payments_Orders_OrderId' AND parent_object_id = OBJECT_ID(N'dbo.Payments')
    )
      ALTER TABLE dbo.Payments DROP CONSTRAINT FK_Payments_Orders_OrderId;

    ALTER TABLE dbo.Payments WITH CHECK
      ADD CONSTRAINT FK_Payments_Orders_OrderId FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id);

    IF NOT EXISTS (
      SELECT 1 FROM sys.indexes
      WHERE name = N'IX_Orders_UserId_CreatedDate' AND object_id = OBJECT_ID(N'dbo.Orders')
    )
      CREATE INDEX IX_Orders_UserId_CreatedDate ON dbo.Orders(UserId, CreatedDate DESC);

    IF NOT EXISTS (
      SELECT 1 FROM sys.indexes
      WHERE name = N'IX_Payments_OrderId' AND object_id = OBJECT_ID(N'dbo.Payments')
    )
      CREATE INDEX IX_Payments_OrderId ON dbo.Payments(OrderId);

    IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    BEGIN
      CREATE TABLE dbo.Products (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
        SKU NVARCHAR(64) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        Description NVARCHAR(2000) NULL,
        Price DECIMAL(18,2) NOT NULL,
        Stock INT NOT NULL CONSTRAINT DF_Products_Stock DEFAULT 0,
        ImageUrl NVARCHAR(2048) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT 1,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Products_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_Products_SKU UNIQUE (SKU),
        CONSTRAINT CK_Products_Price_NonNegative CHECK (Price >= 0),
        CONSTRAINT CK_Products_Stock_NonNegative CHECK (Stock >= 0)
      );
    END;

    IF OBJECT_ID(N'dbo.Addresses', N'U') IS NULL
    BEGIN
      CREATE TABLE dbo.Addresses (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Addresses PRIMARY KEY,
        UserId INT NOT NULL,
        RecipientName NVARCHAR(200) NOT NULL,
        Phone NVARCHAR(30) NOT NULL,
        AddressLine1 NVARCHAR(300) NOT NULL,
        AddressLine2 NVARCHAR(300) NULL,
        City NVARCHAR(100) NOT NULL,
        State NVARCHAR(100) NOT NULL,
        PostalCode NVARCHAR(20) NOT NULL,
        CountryCode CHAR(2) NOT NULL CONSTRAINT DF_Addresses_CountryCode DEFAULT 'IN',
        IsDefault BIT NOT NULL CONSTRAINT DF_Addresses_IsDefault DEFAULT 0,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Addresses_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Addresses_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
      );
      CREATE INDEX IX_Addresses_UserId ON dbo.Addresses(UserId);
      CREATE UNIQUE INDEX UX_Addresses_OneDefaultPerUser
        ON dbo.Addresses(UserId) WHERE IsDefault = 1;
    END;

    IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
    BEGIN
      CREATE TABLE dbo.OrderItems (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
        OrderId INT NOT NULL,
        ProductId INT NOT NULL,
        ProductNameSnapshot NVARCHAR(200) NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL,
        CONSTRAINT FK_OrderItems_Orders_OrderId FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id),
        CONSTRAINT FK_OrderItems_Products_ProductId FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),
        CONSTRAINT CK_OrderItems_Quantity_Positive CHECK (Quantity > 0),
        CONSTRAINT CK_OrderItems_UnitPrice_NonNegative CHECK (UnitPrice >= 0)
      );
      CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
      CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems(ProductId);
      CREATE UNIQUE INDEX UX_OrderItems_Order_Product ON dbo.OrderItems(OrderId, ProductId);
    END;

    IF COL_LENGTH(N'dbo.Orders', N'Amount') IS NOT NULL
      EXEC sys.sp_rename N'dbo.Orders.Amount', N'TotalAmount', N'COLUMN';
    IF COL_LENGTH(N'dbo.Orders', N'CreatedDate') IS NOT NULL
      EXEC sys.sp_rename N'dbo.Orders.CreatedDate', N'CreatedAt', N'COLUMN';
    IF COL_LENGTH(N'dbo.Payments', N'RazorpayPaymentId') IS NOT NULL
      EXEC sys.sp_rename N'dbo.Payments.RazorpayPaymentId', N'ProviderPaymentId', N'COLUMN';
    IF COL_LENGTH(N'dbo.Payments', N'CreatedDate') IS NOT NULL
      EXEC sys.sp_rename N'dbo.Payments.CreatedDate', N'CreatedAt', N'COLUMN';

    IF COL_LENGTH(N'dbo.Orders', N'ProviderOrderId') IS NULL
      ALTER TABLE dbo.Orders ADD ProviderOrderId NVARCHAR(255) NULL;
    IF COL_LENGTH(N'dbo.Payments', N'ProviderOrderId') IS NULL
      ALTER TABLE dbo.Payments ADD ProviderOrderId NVARCHAR(255) NULL;

    IF NOT EXISTS (
      SELECT 1 FROM sys.indexes
      WHERE name = N'UX_Payments_ProviderPaymentId' AND object_id = OBJECT_ID(N'dbo.Payments')
    )
      CREATE UNIQUE INDEX UX_Payments_ProviderPaymentId ON dbo.Payments(ProviderPaymentId);

    IF COL_LENGTH(N'dbo.Orders', N'RazorpayPaymentId') IS NOT NULL
      AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'UX_Orders_RazorpayPaymentId' AND object_id = OBJECT_ID(N'dbo.Orders')
      )
      CREATE UNIQUE INDEX UX_Orders_RazorpayPaymentId ON dbo.Orders(RazorpayPaymentId);

    IF NOT EXISTS (
      SELECT 1 FROM sys.indexes
      WHERE name = N'UX_Orders_ProviderOrderId' AND object_id = OBJECT_ID(N'dbo.Orders')
    )
      CREATE UNIQUE INDEX UX_Orders_ProviderOrderId ON dbo.Orders(ProviderOrderId)
        WHERE ProviderOrderId IS NOT NULL;

    IF NOT EXISTS (
      SELECT 1 FROM sys.indexes
      WHERE name = N'IX_Payments_ProviderOrderId' AND object_id = OBJECT_ID(N'dbo.Payments')
    )
      CREATE INDEX IX_Payments_ProviderOrderId ON dbo.Payments(ProviderOrderId)
        WHERE ProviderOrderId IS NOT NULL;

    INSERT INTO dbo.SchemaMigrations (Version) VALUES (N'001_normalize_ecommerce_schema');
    COMMIT TRANSACTION;
  END TRY
  BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
  END CATCH;
END;
GO
