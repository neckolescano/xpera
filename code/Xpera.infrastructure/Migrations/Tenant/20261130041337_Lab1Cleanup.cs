using System;

using Microsoft.EntityFrameworkCore.Migrations;



#nullable disable



namespace Xpera.infrastructure.Migrations.Tenant

{

    /// <inheritdoc />

    public partial class Lab1Cleanup : Migration

    {

        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)

        {

            // The two views read FullName/Contact, so they go first and come back at the end with the new columns.

            migrationBuilder.Sql("DROP VIEW IF EXISTS CustomerSummary;");

            migrationBuilder.Sql("DROP VIEW IF EXISTS CustomerBalances;");



            migrationBuilder.DropCheckConstraint(

                name: "CK_Sales_PaymentType",

                table: "Sales");



            migrationBuilder.AlterColumn<byte[]>(

                name: "PasswordHash",

                table: "Users",

                type: "varbinary(64)",

                maxLength: 64,

                nullable: false,

                oldClrType: typeof(byte[]),

                oldType: "varbinary(32)",

                oldMaxLength: 32);



            migrationBuilder.AddColumn<string>(

                name: "FirstName",

                table: "Users",

                type: "nvarchar(40)",

                maxLength: 40,

                nullable: false,

                defaultValue: "");



            migrationBuilder.AddColumn<bool>(

                name: "IsActive",

                table: "Users",

                type: "bit",

                nullable: false,

                defaultValue: true);



            migrationBuilder.AddColumn<string>(

                name: "LastName",

                table: "Users",

                type: "nvarchar(40)",

                maxLength: 40,

                nullable: false,

                defaultValue: "");



            migrationBuilder.AddColumn<bool>(

                name: "IsVoided",

                table: "Sales",

                type: "bit",

                nullable: false,

                defaultValue: false);



            migrationBuilder.AddColumn<string>(

                name: "VoidReason",

                table: "Sales",

                type: "nvarchar(200)",

                maxLength: 200,

                nullable: true);



            migrationBuilder.AddColumn<DateTime>(

                name: "VoidedAt",

                table: "Sales",

                type: "datetime2",

                nullable: true);



            migrationBuilder.AddColumn<int>(

                name: "VoidedById",

                table: "Sales",

                type: "int",

                nullable: true);



            migrationBuilder.AddColumn<bool>(

                name: "IsActive",

                table: "Products",

                type: "bit",

                nullable: false,

                defaultValue: true);



            migrationBuilder.AddColumn<decimal>(

                name: "AmountReceived",

                table: "Payments",

                type: "decimal(10,2)",

                precision: 10,

                scale: 2,

                nullable: true);



            migrationBuilder.AddColumn<string>(

                name: "BankName",

                table: "Payments",

                type: "nvarchar(40)",

                maxLength: 40,

                nullable: true);



            migrationBuilder.AddColumn<string>(

                name: "CardLast4",

                table: "Payments",

                type: "nvarchar(4)",

                maxLength: 4,

                nullable: true);



            migrationBuilder.AddColumn<bool>(

                name: "IsVoided",

                table: "Payments",

                type: "bit",

                nullable: false,

                defaultValue: false);



            migrationBuilder.AddColumn<string>(

                name: "Method",

                table: "Payments",

                type: "nvarchar(20)",

                maxLength: 20,

                nullable: false,

                defaultValue: "Cash");



            migrationBuilder.AddColumn<string>(

                name: "PayerName",

                table: "Payments",

                type: "nvarchar(80)",

                maxLength: 80,

                nullable: true);



            migrationBuilder.AddColumn<string>(

                name: "ReferenceNo",

                table: "Payments",

                type: "nvarchar(30)",

                maxLength: 30,

                nullable: true);



            migrationBuilder.AddColumn<int>(

                name: "SaleId",

                table: "Payments",

                type: "int",

                nullable: true);



            migrationBuilder.AddColumn<string>(

                name: "VoidReason",

                table: "Payments",

                type: "nvarchar(200)",

                maxLength: 200,

                nullable: true);



            migrationBuilder.AddColumn<DateTime>(

                name: "VoidedAt",

                table: "Payments",

                type: "datetime2",

                nullable: true);



            migrationBuilder.AddColumn<int>(

                name: "VoidedById",

                table: "Payments",

                type: "int",

                nullable: true);



            migrationBuilder.AddColumn<bool>(

                name: "IsActive",

                table: "Inquiries",

                type: "bit",

                nullable: false,

                defaultValue: true);



            migrationBuilder.AddColumn<bool>(

                name: "IsActive",

                table: "Feedback",

                type: "bit",

                nullable: false,

                defaultValue: true);



            migrationBuilder.AddColumn<string>(

                name: "Address",

                table: "Customers",

                type: "nvarchar(150)",

                maxLength: 150,

                nullable: true);



            migrationBuilder.AddColumn<DateTime>(

                name: "BirthDate",

                table: "Customers",

                type: "date",

                nullable: true);



            migrationBuilder.AddColumn<string>(

                name: "Email",

                table: "Customers",

                type: "nvarchar(100)",

                maxLength: 100,

                nullable: true);



            migrationBuilder.AddColumn<string>(

                name: "FirstName",

                table: "Customers",

                type: "nvarchar(40)",

                maxLength: 40,

                nullable: false,

                defaultValue: "");



            migrationBuilder.AddColumn<bool>(

                name: "IsActive",

                table: "Customers",

                type: "bit",

                nullable: false,

                defaultValue: true);



            migrationBuilder.AddColumn<string>(

                name: "LastName",

                table: "Customers",

                type: "nvarchar(40)",

                maxLength: 40,

                nullable: false,

                defaultValue: "");



            // Contact → MobileNumber: a rename keeps every number (a new column would start empty).

            migrationBuilder.RenameColumn(

                name: "Contact",

                table: "Customers",

                newName: "MobileNumber");



            migrationBuilder.AlterColumn<string>(

                name: "MobileNumber",

                table: "Customers",

                type: "nvarchar(20)",

                maxLength: 20,

                nullable: false,

                oldClrType: typeof(string),

                oldType: "nvarchar(30)",

                oldMaxLength: 30);



            migrationBuilder.AddColumn<string>(

                name: "Sex",

                table: "Customers",

                type: "nvarchar(20)",

                maxLength: 20,

                nullable: true);



            migrationBuilder.AddColumn<bool>(

                name: "IsActive",

                table: "Complaints",

                type: "bit",

                nullable: false,

                defaultValue: true);



            // ---------- moving the existing data into the new columns ----------



            // FullName → FirstName + LastName: the last word is the last name ("Ma. Clara Dela Cruz" → "Ma. Clara Dela" + "Cruz").

            migrationBuilder.Sql(@"EXEC(N'

UPDATE Users SET

    FirstName = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN LTRIM(RTRIM(FullName))

                     ELSE RTRIM(LEFT(LTRIM(RTRIM(FullName)), LEN(LTRIM(RTRIM(FullName))) - CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))))) END,

    LastName  = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN N''''

                     ELSE RIGHT(LTRIM(RTRIM(FullName)), CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))) - 1) END;

UPDATE Customers SET

    FirstName = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN LTRIM(RTRIM(FullName))

                     ELSE RTRIM(LEFT(LTRIM(RTRIM(FullName)), LEN(LTRIM(RTRIM(FullName))) - CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))))) END,

    LastName  = CASE WHEN CHARINDEX('' '', LTRIM(RTRIM(FullName))) = 0 THEN N''''

                     ELSE RIGHT(LTRIM(RTRIM(FullName)), CHARINDEX('' '', REVERSE(LTRIM(RTRIM(FullName)))) - 1) END;')");



            migrationBuilder.DropColumn(

                name: "FullName",

                table: "Users");



            migrationBuilder.DropColumn(

                name: "FullName",

                table: "Customers");



            // Old "Cash" sales were paid in full at checkout: they become "Paid", and each gets the Cash payment it never had,

            // so every peso received is now in Payments (with how it was paid).

            migrationBuilder.Sql(@"EXEC(N'

UPDATE Sales SET PaymentType = N''Paid'' WHERE PaymentType = N''Cash'';

INSERT INTO Payments (CustomerId, SaleId, Amount, PaidOn, CashierId, Method, AmountReceived, IsVoided, IsSynced)

SELECT s.CustomerId, s.SaleId, s.Total, s.SaleDate, s.CashierId, N''Cash'', s.Total, 0, 0

FROM Sales s

WHERE s.PaymentType = N''Paid'' AND NOT EXISTS (SELECT 1 FROM Payments p WHERE p.SaleId = s.SaleId);')");



            migrationBuilder.CreateIndex(

                name: "IX_Sales_SaleDate",

                table: "Sales",

                column: "SaleDate");



            migrationBuilder.CreateIndex(

                name: "IX_Sales_VoidedById",

                table: "Sales",

                column: "VoidedById");



            migrationBuilder.AddCheckConstraint(

                name: "CK_Sales_PaymentType",

                table: "Sales",

                sql: "PaymentType IN (N'Paid', N'Credit')");



            migrationBuilder.CreateIndex(

                name: "IX_Payments_PaidOn",

                table: "Payments",

                column: "PaidOn");



            migrationBuilder.CreateIndex(

                name: "IX_Payments_SaleId",

                table: "Payments",

                column: "SaleId");



            migrationBuilder.CreateIndex(

                name: "IX_Payments_VoidedById",

                table: "Payments",

                column: "VoidedById");



            migrationBuilder.AddCheckConstraint(

                name: "CK_Payments_Cash",

                table: "Payments",

                sql: "Method <> N'Cash' OR AmountReceived >= Amount");



            migrationBuilder.AddCheckConstraint(

                name: "CK_Payments_Method",

                table: "Payments",

                sql: "Method IN (N'Cash', N'GCash', N'Maya', N'Bank transfer', N'Card')");



            migrationBuilder.AddCheckConstraint(

                name: "CK_Payments_Reference",

                table: "Payments",

                sql: "Method = N'Cash' OR ReferenceNo IS NOT NULL");



            migrationBuilder.CreateIndex(

                name: "IX_Customers_LastName_FirstName",

                table: "Customers",

                columns: new[] { "LastName", "FirstName" });



            migrationBuilder.CreateIndex(

                name: "IX_Customers_MobileNumber",

                table: "Customers",

                column: "MobileNumber");



            migrationBuilder.AddCheckConstraint(

                name: "CK_Customers_Sex",

                table: "Customers",

                sql: "Sex IS NULL OR Sex IN (N'Male', N'Female', N'Prefer not to say')");



            migrationBuilder.CreateIndex(

                name: "IX_ActivityLogs_LoggedAt",

                table: "ActivityLogs",

                column: "LoggedAt");



            migrationBuilder.AddForeignKey(

                name: "FK_Payments_Sales_SaleId",

                table: "Payments",

                column: "SaleId",

                principalTable: "Sales",

                principalColumn: "SaleId",

                onDelete: ReferentialAction.Restrict);



            migrationBuilder.AddForeignKey(

                name: "FK_Payments_Users_VoidedById",

                table: "Payments",

                column: "VoidedById",

                principalTable: "Users",

                principalColumn: "UserId",

                onDelete: ReferentialAction.Restrict);



            migrationBuilder.AddForeignKey(

                name: "FK_Sales_Users_VoidedById",

                table: "Sales",

                column: "VoidedById",

                principalTable: "Users",

                principalColumn: "UserId",

                onDelete: ReferentialAction.Restrict);



            // The views again, with first + last name, the mobile number, IsActive, and voided records left out.

            // A balance = credit sales − payments toward them (checkout payments belong to paid sales, so they don't count here).

            migrationBuilder.Sql(@"EXEC(N'CREATE VIEW CustomerBalances AS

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

LEFT JOIN paid ON paid.CustomerId = c.CustomerId;')");



            // A quick summary of each customer for the Customers screen (voided sales don't count as spent).

            migrationBuilder.Sql(@"EXEC(N'CREATE VIEW CustomerSummary AS

SELECT c.CustomerId, c.FirstName + N'' '' + c.LastName AS FullName, c.MobileNumber, c.UsuallyBuys,

       ISNULL(SUM(s.Total), 0) AS Spent,

       MAX(s.SaleDate) AS LastVisit,

       c.IsActive

FROM Customers c

LEFT JOIN Sales s ON s.CustomerId = c.CustomerId AND s.IsVoided = 0

GROUP BY c.CustomerId, c.FirstName, c.LastName, c.MobileNumber, c.UsuallyBuys, c.IsActive;')");

        }



        /// <inheritdoc />

        protected override void Down(MigrationBuilder migrationBuilder)

        {

            // The two views read FullName/Contact, so they go first and come back at the end as they were.

            migrationBuilder.Sql("DROP VIEW IF EXISTS CustomerSummary;");

            migrationBuilder.Sql("DROP VIEW IF EXISTS CustomerBalances;");



            migrationBuilder.DropForeignKey(

                name: "FK_Payments_Sales_SaleId",

                table: "Payments");



            migrationBuilder.DropForeignKey(

                name: "FK_Payments_Users_VoidedById",

                table: "Payments");



            migrationBuilder.DropForeignKey(

                name: "FK_Sales_Users_VoidedById",

                table: "Sales");



            migrationBuilder.DropIndex(

                name: "IX_Sales_SaleDate",

                table: "Sales");



            migrationBuilder.DropIndex(

                name: "IX_Sales_VoidedById",

                table: "Sales");



            migrationBuilder.DropCheckConstraint(

                name: "CK_Sales_PaymentType",

                table: "Sales");



            migrationBuilder.DropIndex(

                name: "IX_Payments_PaidOn",

                table: "Payments");



            migrationBuilder.DropIndex(

                name: "IX_Payments_SaleId",

                table: "Payments");



            migrationBuilder.DropIndex(

                name: "IX_Payments_VoidedById",

                table: "Payments");



            migrationBuilder.DropCheckConstraint(

                name: "CK_Payments_Cash",

                table: "Payments");



            migrationBuilder.DropCheckConstraint(

                name: "CK_Payments_Method",

                table: "Payments");



            migrationBuilder.DropCheckConstraint(

                name: "CK_Payments_Reference",

                table: "Payments");



            migrationBuilder.DropIndex(

                name: "IX_Customers_LastName_FirstName",

                table: "Customers");



            migrationBuilder.DropIndex(

                name: "IX_Customers_MobileNumber",

                table: "Customers");



            migrationBuilder.DropCheckConstraint(

                name: "CK_Customers_Sex",

                table: "Customers");



            migrationBuilder.DropIndex(

                name: "IX_ActivityLogs_LoggedAt",

                table: "ActivityLogs");



            // Back to the old shape: FullName again, Cash sales again, and the checkout payments this migration added are removed.

            migrationBuilder.AddColumn<string>(

                name: "FullName",

                table: "Users",

                type: "nvarchar(80)",

                maxLength: 80,

                nullable: false,

                defaultValue: "");



            migrationBuilder.AddColumn<string>(

                name: "FullName",

                table: "Customers",

                type: "nvarchar(80)",

                maxLength: 80,

                nullable: false,

                defaultValue: "");



            migrationBuilder.Sql(@"EXEC(N'

UPDATE Users SET FullName = LTRIM(RTRIM(FirstName + N'' '' + LastName));

UPDATE Customers SET FullName = LTRIM(RTRIM(FirstName + N'' '' + LastName));

DELETE FROM Payments WHERE SaleId IS NOT NULL;

UPDATE Sales SET PaymentType = N''Cash'' WHERE PaymentType = N''Paid'';')");



            migrationBuilder.DropColumn(

                name: "FirstName",

                table: "Users");



            migrationBuilder.DropColumn(

                name: "IsActive",

                table: "Users");



            migrationBuilder.DropColumn(

                name: "LastName",

                table: "Users");



            migrationBuilder.DropColumn(

                name: "IsVoided",

                table: "Sales");



            migrationBuilder.DropColumn(

                name: "VoidReason",

                table: "Sales");



            migrationBuilder.DropColumn(

                name: "VoidedAt",

                table: "Sales");



            migrationBuilder.DropColumn(

                name: "VoidedById",

                table: "Sales");



            migrationBuilder.DropColumn(

                name: "IsActive",

                table: "Products");



            migrationBuilder.DropColumn(

                name: "AmountReceived",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "BankName",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "CardLast4",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "IsVoided",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "Method",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "PayerName",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "ReferenceNo",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "SaleId",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "VoidReason",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "VoidedAt",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "VoidedById",

                table: "Payments");



            migrationBuilder.DropColumn(

                name: "IsActive",

                table: "Inquiries");



            migrationBuilder.DropColumn(

                name: "IsActive",

                table: "Feedback");



            migrationBuilder.DropColumn(

                name: "Address",

                table: "Customers");



            migrationBuilder.DropColumn(

                name: "BirthDate",

                table: "Customers");



            migrationBuilder.DropColumn(

                name: "Email",

                table: "Customers");



            migrationBuilder.DropColumn(

                name: "FirstName",

                table: "Customers");



            migrationBuilder.DropColumn(

                name: "IsActive",

                table: "Customers");



            migrationBuilder.DropColumn(

                name: "LastName",

                table: "Customers");



            migrationBuilder.AlterColumn<string>(

                name: "MobileNumber",

                table: "Customers",

                type: "nvarchar(30)",

                maxLength: 30,

                nullable: false,

                oldClrType: typeof(string),

                oldType: "nvarchar(20)",

                oldMaxLength: 20);



            migrationBuilder.RenameColumn(

                name: "MobileNumber",

                table: "Customers",

                newName: "Contact");



            migrationBuilder.DropColumn(

                name: "Sex",

                table: "Customers");



            migrationBuilder.DropColumn(

                name: "IsActive",

                table: "Complaints");



            migrationBuilder.AlterColumn<byte[]>(

                name: "PasswordHash",

                table: "Users",

                type: "varbinary(32)",

                maxLength: 32,

                nullable: false,

                oldClrType: typeof(byte[]),

                oldType: "varbinary(64)",

                oldMaxLength: 64);



            migrationBuilder.AddCheckConstraint(

                name: "CK_Sales_PaymentType",

                table: "Sales",

                sql: "PaymentType IN (N'Cash', N'Credit')");



            migrationBuilder.Sql(@"EXEC(N'CREATE VIEW CustomerBalances AS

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

LEFT JOIN paid ON paid.CustomerId = c.CustomerId;')");



            migrationBuilder.Sql(@"EXEC(N'CREATE VIEW CustomerSummary AS

SELECT c.CustomerId, c.FullName, c.Contact, c.UsuallyBuys,

       ISNULL(SUM(s.Total), 0) AS Spent,

       MAX(s.SaleDate) AS LastVisit

FROM Customers c

LEFT JOIN Sales s ON s.CustomerId = c.CustomerId

GROUP BY c.CustomerId, c.FullName, c.Contact, c.UsuallyBuys;')");

        }

    }

}

