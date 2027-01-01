using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tamx.AppBacken.Migrations
{
    /// <inheritdoc />
    public partial class WorkshopAvailabilityDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Bays",
                table: "Workshops",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "CloseTime",
                table: "Workshops",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(18, 0, 0));

            migrationBuilder.AddColumn<int>(
                name: "DayFrom",
                table: "Workshops",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "DayTo",
                table: "Workshops",
                type: "int",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "OpenTime",
                table: "Workshops",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(8, 0, 0));

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "Workshops",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EstimatedHours",
                table: "WorkOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedDate",
                table: "WorkOrders",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Bays",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "CloseTime",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DayFrom",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "DayTo",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "OpenTime",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "Workshops");

            migrationBuilder.DropColumn(
                name: "EstimatedHours",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "StartedDate",
                table: "WorkOrders");
        }
    }
}
