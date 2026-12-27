using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class ReceptionDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DamageNotes",
                table: "WorkOrders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FuelLevel",
                table: "WorkOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Mileage",
                table: "WorkOrders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkOrderEntryPhotos",
                columns: table => new
                {
                    WorkOrderEntryPhotoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    WorkOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    View = table.Column<int>(type: "int", nullable: false),
                    Imagen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RegisterByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CorporationId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderEntryPhotos", x => x.WorkOrderEntryPhotoId);
                    table.ForeignKey(
                        name: "FK_WorkOrderEntryPhotos_Corporations_CorporationId",
                        column: x => x.CorporationId,
                        principalTable: "Corporations",
                        principalColumn: "CorporationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrderEntryPhotos_WorkOrders_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "WorkOrders",
                        principalColumn: "WorkOrderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderEntryPhotos_CorporationId",
                table: "WorkOrderEntryPhotos",
                column: "CorporationId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderEntryPhotos_WorkOrderId_View",
                table: "WorkOrderEntryPhotos",
                columns: new[] { "WorkOrderId", "View" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkOrderEntryPhotos");

            migrationBuilder.DropColumn(
                name: "DamageNotes",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "FuelLevel",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "Mileage",
                table: "WorkOrders");
        }
    }
}
