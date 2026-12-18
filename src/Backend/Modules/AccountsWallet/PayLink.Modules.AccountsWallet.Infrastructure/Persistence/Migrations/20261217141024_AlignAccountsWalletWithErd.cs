using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignAccountsWalletWithErd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "Wallets",
                type: "char(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "Wallets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CapturedAtUtc",
                table: "WalletHolds",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "WalletHolds",
                type: "char(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "EntryType",
                table: "LedgerEntries",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "LedgerEntries",
                type: "char(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "LedgerEntries",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AgentCode",
                table: "AgentProfiles",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BusinessName",
                table: "AgentProfiles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "CommissionEligible",
                table: "AgentProfiles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "AgentProfiles",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "BlockReason",
                table: "Accounts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BlockedUntilUtc",
                table: "Accounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FullName",
                table: "Accounts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_Reference",
                table: "LedgerEntries",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgentProfiles_AgentCode",
                table: "AgentProfiles",
                column: "AgentCode",
                unique: true,
                filter: "[AgentCode] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_PhoneNumber",
                table: "Accounts",
                column: "PhoneNumber",
                unique: true,
                filter: "[PhoneNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_Reference",
                table: "LedgerEntries");

            migrationBuilder.DropIndex(
                name: "IX_AgentProfiles_AgentCode",
                table: "AgentProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_PhoneNumber",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "Wallets");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "Wallets");

            migrationBuilder.DropColumn(
                name: "CapturedAtUtc",
                table: "WalletHolds");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "WalletHolds");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "AgentCode",
                table: "AgentProfiles");

            migrationBuilder.DropColumn(
                name: "BusinessName",
                table: "AgentProfiles");

            migrationBuilder.DropColumn(
                name: "CommissionEligible",
                table: "AgentProfiles");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "AgentProfiles");

            migrationBuilder.DropColumn(
                name: "BlockReason",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "BlockedUntilUtc",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "FullName",
                table: "Accounts");

            migrationBuilder.AlterColumn<string>(
                name: "EntryType",
                table: "LedgerEntries",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);
        }
    }
}
