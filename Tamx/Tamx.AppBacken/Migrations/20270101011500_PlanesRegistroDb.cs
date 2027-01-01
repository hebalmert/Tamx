using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class PlanesRegistroDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowOnPage",
                table: "SoftPlans",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "VehicleLimit",
                table: "SoftPlans",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkshopLimit",
                table: "SoftPlans",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CorporationConsents",
                columns: table => new
                {
                    CorporationConsentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    CorporationId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    AcceptedText = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AcceptedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AcceptedByEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SourceIp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorporationConsents", x => x.CorporationConsentId);
                    table.ForeignKey(
                        name: "FK_CorporationConsents_Corporations_CorporationId",
                        column: x => x.CorporationId,
                        principalTable: "Corporations",
                        principalColumn: "CorporationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlatformSettings",
                columns: table => new
                {
                    PlatformSettingId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsdToCop = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SalesPhone = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    SalesEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformSettings", x => x.PlatformSettingId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CorporationConsents_CorporationId_Version",
                table: "CorporationConsents",
                columns: new[] { "CorporationId", "Version" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CorporationConsents");

            migrationBuilder.DropTable(
                name: "PlatformSettings");

            migrationBuilder.DropColumn(
                name: "ShowOnPage",
                table: "SoftPlans");

            migrationBuilder.DropColumn(
                name: "VehicleLimit",
                table: "SoftPlans");

            migrationBuilder.DropColumn(
                name: "WorkshopLimit",
                table: "SoftPlans");
        }
    }
}
