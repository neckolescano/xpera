IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Customers] (
        [CustomerId] int NOT NULL IDENTITY,
        [FullName] nvarchar(80) NOT NULL,
        [Contact] nvarchar(30) NOT NULL,
        [UsuallyBuys] nvarchar(80) NOT NULL DEFAULT N'',
        [CreatedOn] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        CONSTRAINT [PK_Customers] PRIMARY KEY ([CustomerId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Products] (
        [ProductId] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [Category] nvarchar(40) NOT NULL,
        [Price] decimal(10,2) NOT NULL,
        [IsAvailable] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_Products] PRIMARY KEY ([ProductId]),
        CONSTRAINT [CK_Products_Price] CHECK (Price >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Users] (
        [UserId] int NOT NULL IDENTITY,
        [FullName] nvarchar(80) NOT NULL,
        [Username] nvarchar(40) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'Active',
        [FailedLogins] int NOT NULL DEFAULT 0,
        [PasswordHash] varbinary(32) NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_Users_Role] CHECK (Role IN (N'Admin', N'Cashier', N'Staff')),
        CONSTRAINT [CK_Users_Status] CHECK (Status IN (N'Active', N'Locked'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Complaints] (
        [ComplaintId] int NOT NULL IDENTITY,
        [ComplaintDate] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [CustomerId] int NOT NULL,
        [Details] nvarchar(200) NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'Open',
        CONSTRAINT [PK_Complaints] PRIMARY KEY ([ComplaintId]),
        CONSTRAINT [CK_Complaints_Status] CHECK (Status IN (N'Open', N'In progress', N'Resolved')),
        CONSTRAINT [CK_Complaints_Type] CHECK (Type IN (N'Complaint', N'Warranty claim')),
        CONSTRAINT [FK_Complaints_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Feedback] (
        [FeedbackId] int NOT NULL IDENTITY,
        [FeedbackDate] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [CustomerId] int NOT NULL,
        [Rating] int NOT NULL,
        [Comment] nvarchar(300) NOT NULL DEFAULT N'',
        CONSTRAINT [PK_Feedback] PRIMARY KEY ([FeedbackId]),
        CONSTRAINT [CK_Feedback_Rating] CHECK (Rating BETWEEN 1 AND 5),
        CONSTRAINT [FK_Feedback_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Inquiries] (
        [InquiryId] int NOT NULL IDENTITY,
        [InquiryDate] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [CustomerId] int NOT NULL,
        [Question] nvarchar(200) NOT NULL,
        [ProductId] int NULL,
        [Status] nvarchar(30) NOT NULL DEFAULT N'Open',
        CONSTRAINT [PK_Inquiries] PRIMARY KEY ([InquiryId]),
        CONSTRAINT [CK_Inquiries_Status] CHECK (Status IN (N'Open', N'In progress', N'Waiting for product', N'Resolved')),
        CONSTRAINT [FK_Inquiries_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Inquiries_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Payments] (
        [PaymentId] int NOT NULL IDENTITY,
        [CustomerId] int NOT NULL,
        [Amount] decimal(10,2) NOT NULL,
        [PaidOn] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [CashierId] int NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
        CONSTRAINT [CK_Payments_Amount] CHECK (Amount > 0),
        CONSTRAINT [FK_Payments_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Payments_Users_CashierId] FOREIGN KEY ([CashierId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [Sales] (
        [SaleId] int NOT NULL IDENTITY,
        [ReceiptNo] nvarchar(20) NOT NULL,
        [SaleDate] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [CustomerId] int NOT NULL,
        [CashierId] int NULL,
        [PaymentType] nvarchar(10) NOT NULL,
        [Total] decimal(10,2) NOT NULL,
        [DueDate] date NULL,
        CONSTRAINT [PK_Sales] PRIMARY KEY ([SaleId]),
        CONSTRAINT [CK_Sales_PaymentType] CHECK (PaymentType IN (N'Cash', N'Credit')),
        CONSTRAINT [CK_Sales_Total] CHECK (Total >= 0),
        CONSTRAINT [FK_Sales_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Sales_Users_CashierId] FOREIGN KEY ([CashierId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE TABLE [SaleItems] (
        [SaleItemId] int NOT NULL IDENTITY,
        [SaleId] int NOT NULL,
        [ProductId] int NOT NULL,
        [Quantity] int NOT NULL,
        [UnitPrice] decimal(10,2) NOT NULL,
        CONSTRAINT [PK_SaleItems] PRIMARY KEY ([SaleItemId]),
        CONSTRAINT [CK_SaleItems_Quantity] CHECK (Quantity > 0),
        CONSTRAINT [FK_SaleItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SaleItems_Sales_SaleId] FOREIGN KEY ([SaleId]) REFERENCES [Sales] ([SaleId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Complaints_CustomerId] ON [Complaints] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Feedback_CustomerId] ON [Feedback] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Inquiries_CustomerId] ON [Inquiries] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Inquiries_ProductId] ON [Inquiries] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Payments_CashierId] ON [Payments] ([CashierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Payments_CustomerId] ON [Payments] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Products_Name] ON [Products] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_SaleItems_ProductId] ON [SaleItems] ([ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_SaleItems_SaleId] ON [SaleItems] ([SaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Sales_CashierId] ON [Sales] ([CashierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE INDEX [IX_Sales_CustomerId] ON [Sales] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sales_ReceiptNo] ON [Sales] ([ReceiptNo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    EXEC(N'CREATE VIEW CustomerBalances AS
    WITH credit AS (
        SELECT CustomerId, DueDate, Total,
               SUM(Total) OVER (PARTITION BY CustomerId ORDER BY SaleDate, SaleId) AS RunningTotal
        FROM Sales WHERE PaymentType = N''Credit''
    ), paid AS (
        SELECT CustomerId, SUM(Amount) AS Total FROM Payments GROUP BY CustomerId
    )
    SELECT c.CustomerId,
           c.FullName,
           ISNULL((SELECT SUM(Total) FROM credit WHERE credit.CustomerId = c.CustomerId), 0) - ISNULL(paid.Total, 0) AS Balance,
           (SELECT MIN(DueDate) FROM credit
             WHERE credit.CustomerId = c.CustomerId AND credit.RunningTotal > ISNULL(paid.Total, 0)) AS DueDate
    FROM Customers c
    LEFT JOIN paid ON paid.CustomerId = c.CustomerId;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    EXEC(N'CREATE VIEW CustomerSummary AS
    SELECT c.CustomerId, c.FullName, c.Contact, c.UsuallyBuys,
           ISNULL(SUM(s.Total), 0) AS Spent,
           MAX(s.SaleDate) AS LastVisit
    FROM Customers c
    LEFT JOIN Sales s ON s.CustomerId = c.CustomerId
    GROUP BY c.CustomerId, c.FullName, c.Contact, c.UsuallyBuys;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111094514_InitialTenantCrm'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111094514_InitialTenantCrm', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Users] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Sales] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Products] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Payments] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Feedback] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Customers] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    ALTER TABLE [Complaints] ADD [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    CREATE TABLE [ActivityLogs] (
        [ActivityLogId] int NOT NULL IDENTITY,
        [LoggedAt] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [UserId] int NULL,
        [Action] nvarchar(200) NOT NULL,
        [TableName] nvarchar(40) NULL,
        [RecordId] int NULL,
        CONSTRAINT [PK_ActivityLogs] PRIMARY KEY ([ActivityLogId]),
        CONSTRAINT [FK_ActivityLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    CREATE INDEX [IX_ActivityLogs_TableName_RecordId] ON [ActivityLogs] ([TableName], [RecordId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    CREATE INDEX [IX_ActivityLogs_UserId] ON [ActivityLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117124355_AddSyncTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117124355_AddSyncTracking', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    DROP VIEW IF EXISTS CustomerSummary;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    DROP VIEW IF EXISTS CustomerBalances;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Sales] DROP CONSTRAINT [CK_Sales_PaymentType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Users]') AND [c].[name] = N'PasswordHash');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Users] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Users] ALTER COLUMN [PasswordHash] varbinary(64) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Users] ADD [FirstName] nvarchar(40) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Users] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Users] ADD [LastName] nvarchar(40) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Sales] ADD [IsVoided] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Sales] ADD [VoidReason] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Sales] ADD [VoidedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Sales] ADD [VoidedById] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Products] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [AmountReceived] decimal(10,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [BankName] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [CardLast4] nvarchar(4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [IsVoided] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [Method] nvarchar(20) NOT NULL DEFAULT N'Cash';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [PayerName] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [ReferenceNo] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [SaleId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [VoidReason] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [VoidedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD [VoidedById] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Inquiries] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Feedback] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [Address] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [BirthDate] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [Email] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [FirstName] nvarchar(40) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [LastName] nvarchar(40) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC sp_rename N'[Customers].[Contact]', N'MobileNumber', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'MobileNumber');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Customers] ALTER COLUMN [MobileNumber] nvarchar(20) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Customers] ADD [Sex] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Complaints] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'

    UPDATE Users SET

        FirstName = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN LTRIM(RTRIM(FullName))

                         ELSE RTRIM(LEFT(LTRIM(RTRIM(FullName)), LEN(LTRIM(RTRIM(FullName))) - CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))))) END,

        LastName  = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN N''''

                         ELSE RIGHT(LTRIM(RTRIM(FullName)), CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))) - 1) END;

    UPDATE Customers SET

        FirstName = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN LTRIM(RTRIM(FullName))

                         ELSE RTRIM(LEFT(LTRIM(RTRIM(FullName)), LEN(LTRIM(RTRIM(FullName))) - CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))))) END,

        LastName  = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN N''''

                         ELSE RIGHT(LTRIM(RTRIM(FullName)), CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))) - 1) END;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Users]') AND [c].[name] = N'FullName');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Users] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [Users] DROP COLUMN [FullName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Customers]') AND [c].[name] = N'FullName');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Customers] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Customers] DROP COLUMN [FullName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'

    UPDATE Sales SET PaymentType = N''Paid'' WHERE PaymentType = N''Cash'';

    INSERT INTO Payments (CustomerId, SaleId, Amount, PaidOn, CashierId, Method, AmountReceived, IsVoided, IsSynced)

    SELECT s.CustomerId, s.SaleId, s.Total, s.SaleDate, s.CashierId, N''Cash'', s.Total, 0, 0

    FROM Sales s

    WHERE s.PaymentType = N''Paid'' AND NOT EXISTS (SELECT 1 FROM Payments p WHERE p.SaleId = s.SaleId);')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Sales_SaleDate] ON [Sales] ([SaleDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Sales_VoidedById] ON [Sales] ([VoidedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'ALTER TABLE [Sales] ADD CONSTRAINT [CK_Sales_PaymentType] CHECK (PaymentType IN (N''Paid'', N''Credit''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Payments_PaidOn] ON [Payments] ([PaidOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Payments_SaleId] ON [Payments] ([SaleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Payments_VoidedById] ON [Payments] ([VoidedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'ALTER TABLE [Payments] ADD CONSTRAINT [CK_Payments_Cash] CHECK (Method <> N''Cash'' OR AmountReceived >= Amount)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'ALTER TABLE [Payments] ADD CONSTRAINT [CK_Payments_Method] CHECK (Method IN (N''Cash'', N''GCash'', N''Maya'', N''Bank transfer'', N''Card''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'ALTER TABLE [Payments] ADD CONSTRAINT [CK_Payments_Reference] CHECK (Method = N''Cash'' OR ReferenceNo IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Customers_LastName_FirstName] ON [Customers] ([LastName], [FirstName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_Customers_MobileNumber] ON [Customers] ([MobileNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'ALTER TABLE [Customers] ADD CONSTRAINT [CK_Customers_Sex] CHECK (Sex IS NULL OR Sex IN (N''Male'', N''Female'', N''Prefer not to say''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    CREATE INDEX [IX_ActivityLogs_LoggedAt] ON [ActivityLogs] ([LoggedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Sales_SaleId] FOREIGN KEY ([SaleId]) REFERENCES [Sales] ([SaleId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Users_VoidedById] FOREIGN KEY ([VoidedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    ALTER TABLE [Sales] ADD CONSTRAINT [FK_Sales_Users_VoidedById] FOREIGN KEY ([VoidedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'CREATE VIEW CustomerBalances AS

    WITH credit AS (

        SELECT CustomerId, DueDate, Total,

               SUM(Total) OVER (PARTITION BY CustomerId ORDER BY SaleDate, SaleId) AS RunningTotal

        FROM Sales WHERE PaymentType = N''Credit'' AND IsVoided = 0

    ), paid AS (

        SELECT CustomerId, SUM(Amount) AS Total FROM Payments WHERE SaleId IS NULL AND IsVoided = 0 GROUP BY CustomerId

    )

    SELECT c.CustomerId,

           c.FirstName + N'' '' + c.LastName AS FullName,

           ISNULL((SELECT SUM(Total) FROM credit WHERE credit.CustomerId = c.CustomerId), 0) - ISNULL(paid.Total, 0) AS Balance,

           (SELECT MIN(DueDate) FROM credit

             WHERE credit.CustomerId = c.CustomerId AND credit.RunningTotal > ISNULL(paid.Total, 0)) AS DueDate,

           c.IsActive

    FROM Customers c

    LEFT JOIN paid ON paid.CustomerId = c.CustomerId;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    EXEC(N'CREATE VIEW CustomerSummary AS

    SELECT c.CustomerId, c.FirstName + N'' '' + c.LastName AS FullName, c.MobileNumber, c.UsuallyBuys,

           ISNULL(SUM(s.Total), 0) AS Spent,

           MAX(s.SaleDate) AS LastVisit,

           c.IsActive

    FROM Customers c

    LEFT JOIN Sales s ON s.CustomerId = c.CustomerId AND s.IsVoided = 0

    GROUP BY c.CustomerId, c.FirstName, c.LastName, c.MobileNumber, c.UsuallyBuys, c.IsActive;')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130041337_Lab1Cleanup'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130041337_Lab1Cleanup', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    ALTER TABLE [Sales] ADD [Discount] decimal(10,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    CREATE TABLE [Campaigns] (
        [CampaignId] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Reason] nvarchar(40) NOT NULL,
        [Goal] nvarchar(200) NOT NULL,
        [GoalCount] int NOT NULL,
        [TargetRule] nvarchar(60) NOT NULL,
        [RewardType] nvarchar(20) NOT NULL,
        [RewardValue] decimal(10,2) NOT NULL,
        [StartsOn] date NOT NULL,
        [EndsOn] date NOT NULL,
        [CreatedById] int NULL,
        [CreatedOn] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_Campaigns] PRIMARY KEY ([CampaignId]),
        CONSTRAINT [CK_Campaigns_Dates] CHECK (EndsOn >= StartsOn),
        CONSTRAINT [CK_Campaigns_GoalCount] CHECK (GoalCount >= 0),
        CONSTRAINT [CK_Campaigns_Kind] CHECK (Kind IN (N'Promo', N'Loyalty reward')),
        CONSTRAINT [CK_Campaigns_Reward] CHECK (RewardValue > 0 AND (RewardType <> N'Percent off' OR RewardValue <= 50)),
        CONSTRAINT [CK_Campaigns_RewardType] CHECK (RewardType IN (N'Percent off', N'Peso off')),
        CONSTRAINT [FK_Campaigns_Users_CreatedById] FOREIGN KEY ([CreatedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    CREATE TABLE [CampaignTargets] (
        [CampaignTargetId] int NOT NULL IDENTITY,
        [CampaignId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [AddedOn] date NOT NULL DEFAULT (CAST(GETDATE() AS DATE)),
        [ContactMethod] nvarchar(20) NULL,
        [ContactResult] nvarchar(20) NULL,
        [ContactedOn] date NULL,
        [ContactedById] int NULL,
        [Note] nvarchar(150) NULL,
        [RedeemedSaleId] int NULL,
        [IsSynced] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_CampaignTargets] PRIMARY KEY ([CampaignTargetId]),
        CONSTRAINT [CK_CampaignTargets_Method] CHECK (ContactMethod IS NULL OR ContactMethod IN (N'Call', N'Text', N'In person')),
        CONSTRAINT [CK_CampaignTargets_Result] CHECK (ContactResult IS NULL OR ContactResult IN (N'Will visit', N'Interested', N'Not interested', N'No answer', N'Wrong number')),
        CONSTRAINT [FK_CampaignTargets_Campaigns_CampaignId] FOREIGN KEY ([CampaignId]) REFERENCES [Campaigns] ([CampaignId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CampaignTargets_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([CustomerId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CampaignTargets_Sales_RedeemedSaleId] FOREIGN KEY ([RedeemedSaleId]) REFERENCES [Sales] ([SaleId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CampaignTargets_Users_ContactedById] FOREIGN KEY ([ContactedById]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    EXEC(N'ALTER TABLE [Sales] ADD CONSTRAINT [CK_Sales_Discount] CHECK (Discount >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    CREATE INDEX [IX_Campaigns_CreatedById] ON [Campaigns] ([CreatedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CampaignTargets_CampaignId_CustomerId] ON [CampaignTargets] ([CampaignId], [CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    CREATE INDEX [IX_CampaignTargets_ContactedById] ON [CampaignTargets] ([ContactedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    CREATE INDEX [IX_CampaignTargets_CustomerId] ON [CampaignTargets] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CampaignTargets_RedeemedSaleId] ON [CampaignTargets] ([RedeemedSaleId]) WHERE [RedeemedSaleId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130065103_AddRetentionCampaigns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130065103_AddRetentionCampaigns', N'10.0.14');
END;

COMMIT;
GO

