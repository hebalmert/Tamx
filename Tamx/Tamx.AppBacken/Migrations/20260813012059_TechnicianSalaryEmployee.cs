using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class TechnicianSalaryEmployee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TechnicianId",
                table: "Employees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employees_TechnicianId",
                table: "Employees",
                column: "TechnicianId");

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Technicians_TechnicianId",
                table: "Employees",
                column: "TechnicianId",
                principalTable: "Technicians",
                principalColumn: "TechnicianId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Employees_Technicians_TechnicianId",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_Employees_TechnicianId",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "TechnicianId",
                table: "Employees");
        }
    }
}
