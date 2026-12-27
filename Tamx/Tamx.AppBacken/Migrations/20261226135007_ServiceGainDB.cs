using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class ServiceGainDB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Gain",
                table: "ServiceClients",
                type: "decimal(18,4)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Gain",
                table: "ServiceClients");
        }
    }
}
