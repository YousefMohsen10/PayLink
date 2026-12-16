using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBillerCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Billers",
                columns: table => new
                {
                    BillerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Protocol = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Billers", x => x.BillerId);
                });

            migrationBuilder.CreateTable(
                name: "BillerServices",
                columns: table => new
                {
                    BillerServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MinimumAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MaximumAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillerServices", x => x.BillerServiceId);
                    table.CheckConstraint("CK_BillerServices_AmountRange", "[MinimumAmount] > 0 AND [MaximumAmount] >= [MinimumAmount]");
                    table.ForeignKey(
                        name: "FK_BillerServices_Billers_BillerId",
                        column: x => x.BillerId,
                        principalTable: "Billers",
                        principalColumn: "BillerId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BillerRequiredFields",
                columns: table => new
                {
                    BillerRequiredFieldId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillerServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillerRequiredFields", x => x.BillerRequiredFieldId);
                    table.ForeignKey(
                        name: "FK_BillerRequiredFields_BillerServices_BillerServiceId",
                        column: x => x.BillerServiceId,
                        principalTable: "BillerServices",
                        principalColumn: "BillerServiceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BillerRequiredFields_BillerServiceId_FieldName",
                table: "BillerRequiredFields",
                columns: new[] { "BillerServiceId", "FieldName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Billers_BillerCode",
                table: "Billers",
                column: "BillerCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BillerServices_BillerId_ServiceCode",
                table: "BillerServices",
                columns: new[] { "BillerId", "ServiceCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BillerRequiredFields");

            migrationBuilder.DropTable(
                name: "BillerServices");

            migrationBuilder.DropTable(
                name: "Billers");
        }
    }
}
