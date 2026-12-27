using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class AddPhonePartsDB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodeCountry",
                table: "Usuarios",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeNumber",
                table: "Usuarios",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeCountry",
                table: "Technicians",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeNumber",
                table: "Technicians",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeCountry",
                table: "Managers",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeNumber",
                table: "Managers",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeCountry",
                table: "Clients",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeNumber",
                table: "Clients",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodeCountry",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "CodeNumber",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "CodeCountry",
                table: "Technicians");

            migrationBuilder.DropColumn(
                name: "CodeNumber",
                table: "Technicians");

            migrationBuilder.DropColumn(
                name: "CodeCountry",
                table: "Managers");

            migrationBuilder.DropColumn(
                name: "CodeNumber",
                table: "Managers");

            migrationBuilder.DropColumn(
                name: "CodeCountry",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "CodeNumber",
                table: "Clients");
        }
    }
}
