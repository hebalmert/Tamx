using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class WorkshopsDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopId",
                table: "WorkOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopId",
                table: "Usuarios",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopId",
                table: "Technicians",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopId",
                table: "ProductStorages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WorkshopId",
                table: "AspNetUsers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Workshops",
                columns: table => new
                {
                    WorkshopId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CodeCountry = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                    CodeNumber = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CorporationId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workshops", x => x.WorkshopId);
                    table.ForeignKey(
                        name: "FK_Workshops_Corporations_CorporationId",
                        column: x => x.CorporationId,
                        principalTable: "Corporations",
                        principalColumn: "CorporationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_WorkshopId",
                table: "WorkOrders",
                column: "WorkshopId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_WorkshopId",
                table: "Usuarios",
                column: "WorkshopId");

            migrationBuilder.CreateIndex(
                name: "IX_Technicians_WorkshopId",
                table: "Technicians",
                column: "WorkshopId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductStorages_WorkshopId",
                table: "ProductStorages",
                column: "WorkshopId");

            migrationBuilder.CreateIndex(
                name: "IX_Workshops_CorporationId_Name",
                table: "Workshops",
                columns: new[] { "CorporationId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductStorages_Workshops_WorkshopId",
                table: "ProductStorages",
                column: "WorkshopId",
                principalTable: "Workshops",
                principalColumn: "WorkshopId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Technicians_Workshops_WorkshopId",
                table: "Technicians",
                column: "WorkshopId",
                principalTable: "Workshops",
                principalColumn: "WorkshopId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Workshops_WorkshopId",
                table: "Usuarios",
                column: "WorkshopId",
                principalTable: "Workshops",
                principalColumn: "WorkshopId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WorkOrders_Workshops_WorkshopId",
                table: "WorkOrders",
                column: "WorkshopId",
                principalTable: "Workshops",
                principalColumn: "WorkshopId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductStorages_Workshops_WorkshopId",
                table: "ProductStorages");

            migrationBuilder.DropForeignKey(
                name: "FK_Technicians_Workshops_WorkshopId",
                table: "Technicians");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Workshops_WorkshopId",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkOrders_Workshops_WorkshopId",
                table: "WorkOrders");

            migrationBuilder.DropTable(
                name: "Workshops");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrders_WorkshopId",
                table: "WorkOrders");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_WorkshopId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Technicians_WorkshopId",
                table: "Technicians");

            migrationBuilder.DropIndex(
                name: "IX_ProductStorages_WorkshopId",
                table: "ProductStorages");

            migrationBuilder.DropColumn(
                name: "WorkshopId",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "WorkshopId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "WorkshopId",
                table: "Technicians");

            migrationBuilder.DropColumn(
                name: "WorkshopId",
                table: "ProductStorages");

            migrationBuilder.DropColumn(
                name: "WorkshopId",
                table: "AspNetUsers");
        }
    }
}
