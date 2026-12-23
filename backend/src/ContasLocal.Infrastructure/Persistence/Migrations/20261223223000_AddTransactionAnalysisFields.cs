using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ContasLocal.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261223223000_AddTransactionAnalysisFields")]
public sealed class AddTransactionAnalysisFields : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BillForecastMonth",
            schema: "finance",
            table: "Transactions",
            type: "nvarchar(7)",
            maxLength: 7,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OperationType",
            schema: "finance",
            table: "Transactions",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OperationTypeAdditionalInfo",
            schema: "finance",
            table: "Transactions",
            type: "nvarchar(240)",
            maxLength: 240,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ProviderStatus",
            schema: "finance",
            table: "Transactions",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "BillForecastMonth", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "OperationType", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "OperationTypeAdditionalInfo", schema: "finance", table: "Transactions");
        migrationBuilder.DropColumn(name: "ProviderStatus", schema: "finance", table: "Transactions");
    }
}
