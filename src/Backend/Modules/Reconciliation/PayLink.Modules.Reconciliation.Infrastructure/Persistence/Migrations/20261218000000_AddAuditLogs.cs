using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ReconciliationDbContext))]
[Migration("20261218000000_AddAuditLogs")]
public sealed class AddAuditLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                AuditLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ActorAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ActorRole = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Action = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                EntityReference = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                OldValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                NewValues = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AuditLogs", x => x.AuditLogId));

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_OccurredAt",
            table: "AuditLogs",
            column: "OccurredAt");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_Entity",
            table: "AuditLogs",
            columns: new[] { "EntityType", "EntityReference" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_ActorAccountId",
            table: "AuditLogs",
            column: "ActorAccountId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "AuditLogs");
}
