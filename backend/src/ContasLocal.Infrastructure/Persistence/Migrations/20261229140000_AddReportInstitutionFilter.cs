using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ContasLocal.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261229140000_AddReportInstitutionFilter")]
public sealed class AddReportInstitutionFilter : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<string>(
            name: "InstitutionBank",
            schema: "finance",
            table: "ReportJobs",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "InstitutionBank", schema: "finance", table: "ReportJobs");
}
