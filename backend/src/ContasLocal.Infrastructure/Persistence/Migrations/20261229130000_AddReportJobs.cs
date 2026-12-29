using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ContasLocal.Infrastructure.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261229130000_AddReportJobs")]
public sealed class AddReportJobs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReportJobs",
            schema: "finance",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                PublicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Month = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                Format = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Attempts = table.Column<int>(type: "int", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                AvailableAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                LockedUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                Content = table.Column<byte[]>(type: "varbinary(max)", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_ReportJobs", job => job.Id));

        migrationBuilder.CreateIndex(
            name: "IX_ReportJobs_PublicId",
            schema: "finance",
            table: "ReportJobs",
            column: "PublicId",
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_ReportJobs_Status_AvailableAtUtc_CreatedAtUtc",
            schema: "finance",
            table: "ReportJobs",
            columns: ["Status", "AvailableAtUtc", "CreatedAtUtc"]);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "ReportJobs", schema: "finance");
}
