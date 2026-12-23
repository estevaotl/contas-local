using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContasLocal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceAnalysisMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "BillPostDate",
                schema: "finance",
                table: "Transactions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FeeType",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FeeTypeAdditionalInfo",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MerchantBusinessName",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MerchantCategory",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MerchantCnae",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MerchantCnpj",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MerchantName",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherCreditsAdditionalInfo",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherCreditsType",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PayeeMcc",
                schema: "finance",
                table: "Transactions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderCategory",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderCategoryId",
                schema: "finance",
                table: "Transactions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TransactionDateTime",
                schema: "finance",
                table: "Transactions",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsInstallments",
                schema: "finance",
                table: "Invoices",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumPaymentAmount",
                schema: "finance",
                table: "Invoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InvoiceFinanceCharges",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    ProviderChargeId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    AdditionalInfo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceFinanceCharges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceFinanceCharges_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "finance",
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InvoicePayments",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    ProviderPaymentId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ValueType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PaymentMode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoicePayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoicePayments_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalSchema: "finance",
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceFinanceCharges_InvoiceId",
                schema: "finance",
                table: "InvoiceFinanceCharges",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoicePayments_InvoiceId",
                schema: "finance",
                table: "InvoicePayments",
                column: "InvoiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvoiceFinanceCharges",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "InvoicePayments",
                schema: "finance");

            migrationBuilder.DropColumn(
                name: "BillPostDate",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "FeeType",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "FeeTypeAdditionalInfo",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "MerchantBusinessName",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "MerchantCategory",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "MerchantCnae",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "MerchantCnpj",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "MerchantName",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "OtherCreditsAdditionalInfo",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "OtherCreditsType",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "PayeeMcc",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ProviderCategory",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ProviderCategoryId",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "TransactionDateTime",
                schema: "finance",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "AllowsInstallments",
                schema: "finance",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "MinimumPaymentAmount",
                schema: "finance",
                table: "Invoices");
        }
    }
}
