using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ReconciliationDbContext))]
[Migration("20261218100000_AddPaymentOutcomeProjection")]
public sealed class AddPaymentOutcomeProjection : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReconciliationPaymentOutcomes",
            columns: table => new
            {
                EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PaymentReference = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                BillerName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                BillAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                ServiceFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Outcome = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_ReconciliationPaymentOutcomes", x => x.EventId));

        migrationBuilder.CreateIndex("IX_ReconciliationPaymentOutcomes_PaymentId_OccurredAtUtc",
            "ReconciliationPaymentOutcomes", new[] { "PaymentId", "OccurredAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("ReconciliationPaymentOutcomes");
}
