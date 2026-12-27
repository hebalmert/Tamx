using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class OrderProductsDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkOrderDetailParts_CorporationId_WorkOrderDetailId_ProductId_ProductStorageId",
                table: "WorkOrderDetailParts");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkOrderDetailId",
                table: "WorkOrderDetailParts",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "WorkOrderId",
                table: "WorkOrderDetailParts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkOrderDetailId",
                table: "SellDetails",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderDetailParts_CorporationId_WorkOrderId_ProductId_ProductStorageId",
                table: "WorkOrderDetailParts",
                columns: new[] { "CorporationId", "WorkOrderId", "ProductId", "ProductStorageId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderDetailParts_WorkOrderId",
                table: "WorkOrderDetailParts",
                column: "WorkOrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkOrderDetailParts_WorkOrders_WorkOrderId",
                table: "WorkOrderDetailParts",
                column: "WorkOrderId",
                principalTable: "WorkOrders",
                principalColumn: "WorkOrderId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkOrderDetailParts_WorkOrders_WorkOrderId",
                table: "WorkOrderDetailParts");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrderDetailParts_CorporationId_WorkOrderId_ProductId_ProductStorageId",
                table: "WorkOrderDetailParts");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrderDetailParts_WorkOrderId",
                table: "WorkOrderDetailParts");

            migrationBuilder.DropColumn(
                name: "WorkOrderId",
                table: "WorkOrderDetailParts");

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkOrderDetailId",
                table: "WorkOrderDetailParts",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "WorkOrderDetailId",
                table: "SellDetails",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderDetailParts_CorporationId_WorkOrderDetailId_ProductId_ProductStorageId",
                table: "WorkOrderDetailParts",
                columns: new[] { "CorporationId", "WorkOrderDetailId", "ProductId", "ProductStorageId" },
                unique: true);
        }
    }
}
