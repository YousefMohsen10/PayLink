using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ReconciliationDbContext))]
[Migration("20261217000000_InitialReconciliation")]
public sealed class InitialReconciliation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReconciliationReports",
            columns: table => new
            {
                ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BillerCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_ReconciliationReports", x => x.ReportId));

        migrationBuilder.CreateIndex(
            name: "IX_ReconciliationReports_BillerCode_BusinessDate",
            table: "ReconciliationReports",
            columns: new[] { "BillerCode", "BusinessDate" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "ReconciliationReports");
}
