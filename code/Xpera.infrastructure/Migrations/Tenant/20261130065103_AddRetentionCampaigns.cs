using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xpera.infrastructure.Migrations.Tenant
{
    /// <inheritdoc />
    public partial class AddRetentionCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Discount",
                table: "Sales",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "Campaigns",
                columns: table => new
                {
                    CampaignId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    GoalCount = table.Column<int>(type: "int", nullable: false),
                    TargetRule = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    RewardType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RewardValue = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    StartsOn = table.Column<DateTime>(type: "date", nullable: false),
                    EndsOn = table.Column<DateTime>(type: "date", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "date", nullable: false, defaultValueSql: "CAST(GETDATE() AS DATE)"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsSynced = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaigns", x => x.CampaignId);
                    table.CheckConstraint("CK_Campaigns_Dates", "EndsOn >= StartsOn");
                    table.CheckConstraint("CK_Campaigns_GoalCount", "GoalCount >= 0");
                    table.CheckConstraint("CK_Campaigns_Kind", "Kind IN (N'Promo', N'Loyalty reward')");
                    table.CheckConstraint("CK_Campaigns_Reward", "RewardValue > 0 AND (RewardType <> N'Percent off' OR RewardValue <= 50)");
                    table.CheckConstraint("CK_Campaigns_RewardType", "RewardType IN (N'Percent off', N'Peso off')");
                    table.ForeignKey(
                        name: "FK_Campaigns_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CampaignTargets",
                columns: table => new
                {
                    CampaignTargetId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    AddedOn = table.Column<DateTime>(type: "date", nullable: false, defaultValueSql: "CAST(GETDATE() AS DATE)"),
                    ContactMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContactResult = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContactedOn = table.Column<DateTime>(type: "date", nullable: true),
                    ContactedById = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RedeemedSaleId = table.Column<int>(type: "int", nullable: true),
                    IsSynced = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignTargets", x => x.CampaignTargetId);
                    table.CheckConstraint("CK_CampaignTargets_Method", "ContactMethod IS NULL OR ContactMethod IN (N'Call', N'Text', N'In person')");
                    table.CheckConstraint("CK_CampaignTargets_Result", "ContactResult IS NULL OR ContactResult IN (N'Will visit', N'Interested', N'Not interested', N'No answer', N'Wrong number')");
                    table.ForeignKey(
                        name: "FK_CampaignTargets_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "Campaigns",
                        principalColumn: "CampaignId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampaignTargets_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampaignTargets_Sales_RedeemedSaleId",
                        column: x => x.RedeemedSaleId,
                        principalTable: "Sales",
                        principalColumn: "SaleId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CampaignTargets_Users_ContactedById",
                        column: x => x.ContactedById,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Sales_Discount",
                table: "Sales",
                sql: "Discount >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_CreatedById",
                table: "Campaigns",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_CampaignId_CustomerId",
                table: "CampaignTargets",
                columns: new[] { "CampaignId", "CustomerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_ContactedById",
                table: "CampaignTargets",
                column: "ContactedById");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_CustomerId",
                table: "CampaignTargets",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTargets_RedeemedSaleId",
                table: "CampaignTargets",
                column: "RedeemedSaleId",
                unique: true,
                filter: "[RedeemedSaleId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampaignTargets");

            migrationBuilder.DropTable(
                name: "Campaigns");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Sales_Discount",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "Discount",
                table: "Sales");
        }
    }
}
