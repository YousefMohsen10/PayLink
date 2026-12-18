using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace PayLink.Modules.Notifications.Infrastructure.Persistence.Migrations;

[DbContext(typeof(NotificationsDbContext))]
[Migration("20261218101000_AddNotificationEventDeduplication")]
public sealed class AddNotificationEventDeduplication : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>("IntegrationEventId", "Notifications", type: "uniqueidentifier", nullable: true);
        migrationBuilder.CreateIndex("IX_Notifications_IntegrationEventId_Channel", "Notifications",
            new[] { "IntegrationEventId", "Channel" }, unique: true, filter: "[IntegrationEventId] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_Notifications_IntegrationEventId_Channel", "Notifications");
        migrationBuilder.DropColumn("IntegrationEventId", "Notifications");
    }
}
