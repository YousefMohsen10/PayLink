using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFraudChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountBlockStates",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VerificationTier = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsManuallyBlocked = table.Column<bool>(type: "bit", nullable: false),
                    ManualBlockReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VelocityBlockedUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VelocityBlockReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountBlockStates", x => x.AccountId);
                });

            migrationBuilder.CreateTable(
                name: "FraudConfigurations",
                columns: table => new
                {
                    FraudConfigId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BasicDailyLimit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VerifiedDailyLimit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MinSinglePayment = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    MaxSinglePayment = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VelocityMaxAttempts = table.Column<int>(type: "int", nullable: false),
                    VelocityWindowSeconds = table.Column<int>(type: "int", nullable: false),
                    VelocityBlockMinutes = table.Column<int>(type: "int", nullable: false),
                    UpdatedByAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FraudConfigurations", x => x.FraudConfigId);
                });

            migrationBuilder.CreateTable(
                name: "FraudPaymentAttempts",
                columns: table => new
                {
                    AttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BillAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AttemptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FraudPaymentAttempts", x => x.AttemptId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FraudPaymentAttempts_AccountId_AttemptedAtUtc",
                table: "FraudPaymentAttempts",
                columns: new[] { "AccountId", "AttemptedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FraudPaymentAttempts_PaymentId",
                table: "FraudPaymentAttempts",
                column: "PaymentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountBlockStates");

            migrationBuilder.DropTable(
                name: "FraudConfigurations");

            migrationBuilder.DropTable(
                name: "FraudPaymentAttempts");
        }
    }
}
