using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBillerIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BillerCallbackLogs",
                columns: table => new
                {
                    BillerCallbackLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ExternalCallbackId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PayloadHash = table.Column<string>(type: "char(64)", maxLength: 64, nullable: false),
                    IsDuplicate = table.Column<bool>(type: "bit", nullable: false),
                    SignatureValid = table.Column<bool>(type: "bit", nullable: false),
                    RawPayload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillerCallbackLogs", x => x.BillerCallbackLogId);
                });

            migrationBuilder.CreateTable(
                name: "BillerTransactions",
                columns: table => new
                {
                    BillerTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BillerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ServiceCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AdapterKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BillAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    BillerReference = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ExternalAckReceived = table.Column<bool>(type: "bit", nullable: false),
                    RetryCount = table.Column<int>(type: "int", nullable: false),
                    NextRetryAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillerTransactions", x => x.BillerTransactionId);
                    table.CheckConstraint("CK_BillerTransactions_Amount_Positive", "[BillAmount] > 0");
                });

            migrationBuilder.CreateTable(
                name: "BillerRetrySchedules",
                columns: table => new
                {
                    BillerRetryScheduleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillerTransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    CommandType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ScheduledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExecutedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillerRetrySchedules", x => x.BillerRetryScheduleId);
                    table.ForeignKey(
                        name: "FK_BillerRetrySchedules_BillerTransactions_BillerTransactionId",
                        column: x => x.BillerTransactionId,
                        principalTable: "BillerTransactions",
                        principalColumn: "BillerTransactionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BillerCallbackLogs_BillerCode_PaymentReference_ExternalCallbackId",
                table: "BillerCallbackLogs",
                columns: new[] { "BillerCode", "PaymentReference", "ExternalCallbackId" },
                unique: true,
                filter: "[IsDuplicate] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BillerCallbackLogs_PaymentReference",
                table: "BillerCallbackLogs",
                column: "PaymentReference");

            migrationBuilder.CreateIndex(
                name: "IX_BillerRetrySchedules_BillerTransactionId_AttemptNumber",
                table: "BillerRetrySchedules",
                columns: new[] { "BillerTransactionId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillerRetrySchedules_Outcome_ScheduledAtUtc",
                table: "BillerRetrySchedules",
                columns: new[] { "Outcome", "ScheduledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BillerTransactions_PaymentReference",
                table: "BillerTransactions",
                column: "PaymentReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillerTransactions_Status_NextRetryAtUtc",
                table: "BillerTransactions",
                columns: new[] { "Status", "NextRetryAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BillerCallbackLogs");

            migrationBuilder.DropTable(
                name: "BillerRetrySchedules");

            migrationBuilder.DropTable(
                name: "BillerTransactions");
        }
    }
}
