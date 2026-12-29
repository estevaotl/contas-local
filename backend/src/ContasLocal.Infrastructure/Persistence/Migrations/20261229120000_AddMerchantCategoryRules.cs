using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ContasLocal.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261229120000_AddMerchantCategoryRules")]
public sealed class AddMerchantCategoryRules : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MerchantCategoryRules",
            schema: "finance",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MerchantKey = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                MerchantName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_MerchantCategoryRules", rule => rule.Id));

        migrationBuilder.CreateIndex(
            name: "IX_MerchantCategoryRules_MerchantKey",
            schema: "finance",
            table: "MerchantCategoryRules",
            column: "MerchantKey",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "MerchantCategoryRules", schema: "finance");
}
