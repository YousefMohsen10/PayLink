using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignBillerCatalogWithErd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "BillerServices",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "BillerServices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SupportsInquiry",
                table: "BillerServices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AdapterKey",
                table: "Billers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IntegrationType",
                table: "Billers",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DataType",
                table: "BillerRequiredFields",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ValidationRegex",
                table: "BillerRequiredFields",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "BillerServices");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "BillerServices");

            migrationBuilder.DropColumn(
                name: "SupportsInquiry",
                table: "BillerServices");

            migrationBuilder.DropColumn(
                name: "AdapterKey",
                table: "Billers");

            migrationBuilder.DropColumn(
                name: "IntegrationType",
                table: "Billers");

            migrationBuilder.DropColumn(
                name: "DataType",
                table: "BillerRequiredFields");

            migrationBuilder.DropColumn(
                name: "ValidationRegex",
                table: "BillerRequiredFields");
        }
    }
}
