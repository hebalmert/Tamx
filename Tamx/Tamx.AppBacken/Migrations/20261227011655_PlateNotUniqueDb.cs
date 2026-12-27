using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class PlateNotUniqueDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehicles_CorporationId_Plate",
                table: "Vehicles");

            migrationBuilder.AddColumn<string>(
                name: "VehiclePlate",
                table: "WorkOrders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_CorporationId_Plate",
                table: "Vehicles",
                columns: new[] { "CorporationId", "Plate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehicles_CorporationId_Plate",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "VehiclePlate",
                table: "WorkOrders");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_CorporationId_Plate",
                table: "Vehicles",
                columns: new[] { "CorporationId", "Plate" },
                unique: true);
        }
    }
}
