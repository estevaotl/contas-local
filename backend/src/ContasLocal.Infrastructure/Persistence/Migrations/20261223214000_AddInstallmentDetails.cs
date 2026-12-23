using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ContasLocal.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261223214000_AddInstallmentDetails")]
public sealed class AddInstallmentDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "InstallmentNumber",
            schema: "finance",
            table: "Transactions",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "InstallmentPurchaseTotalAmount",
            schema: "finance",
            table: "Transactions",
            type: "decimal(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentType",
            schema: "finance",
            table: "Transactions",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "PurchaseDate",
            schema: "finance",
            table: "Transactions",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TotalInstallments",
            schema: "finance",
            table: "Transactions",
            type: "int",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "InstallmentNumber", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "InstallmentPurchaseTotalAmount", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "PaymentType", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "PurchaseDate", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "TotalInstallments", schema: "finance", table: "Transactions");
    }
}
