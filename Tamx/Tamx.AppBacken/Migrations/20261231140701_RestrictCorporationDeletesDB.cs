using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class RestrictCorporationDeletesDB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceCategories_Corporations_CorporationId",
                table: "ServiceCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceClients_Corporations_CorporationId",
                table: "ServiceClients");

            migrationBuilder.DropForeignKey(
                name: "FK_Zones_Corporations_CorporationId",
                table: "Zones");

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethod",
                table: "PayrollPeriods",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceCategories_Corporations_CorporationId",
                table: "ServiceCategories",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "CorporationId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceClients_Corporations_CorporationId",
                table: "ServiceClients",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "CorporationId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Zones_Corporations_CorporationId",
                table: "Zones",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "CorporationId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceCategories_Corporations_CorporationId",
                table: "ServiceCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceClients_Corporations_CorporationId",
                table: "ServiceClients");

            migrationBuilder.DropForeignKey(
                name: "FK_Zones_Corporations_CorporationId",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "PayrollPeriods");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceCategories_Corporations_CorporationId",
                table: "ServiceCategories",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "CorporationId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceClients_Corporations_CorporationId",
                table: "ServiceClients",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "CorporationId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Zones_Corporations_CorporationId",
                table: "Zones",
                column: "CorporationId",
                principalTable: "Corporations",
                principalColumn: "CorporationId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
