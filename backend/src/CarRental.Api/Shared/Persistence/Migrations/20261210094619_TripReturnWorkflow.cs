using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TripReturnWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_booking_exception_type",
                schema: "dbo",
                table: "booking_exceptions");

            migrationBuilder.AddColumn<bool>(
                name: "collateral_returned",
                schema: "dbo",
                table: "bookings",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "pickup_ready_at",
                schema: "dbo",
                table: "bookings",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "return_ready_at",
                schema: "dbo",
                table: "bookings",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "trip_flow_version",
                schema: "dbo",
                table: "bookings",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_booking_exception_type",
                schema: "dbo",
                table: "booking_exceptions",
                sql: "[exception_type] IN ('RENTER_NO_SHOW','OWNER_NO_SHOW','VEHICLE_MISMATCH','COLLATERAL_UNAVAILABLE','VEHICLE_UNAVAILABLE','ELIGIBILITY_FAILED','TRIP_OVERDUE','TRIP_EARLY_END','FALSE_TRIP_STATUS','OTHER','VEHICLE_DAMAGE','COLLATERAL_NOT_RETURNED')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_booking_exception_type",
                schema: "dbo",
                table: "booking_exceptions");

            migrationBuilder.DropColumn(
                name: "collateral_returned",
                schema: "dbo",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "pickup_ready_at",
                schema: "dbo",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "return_ready_at",
                schema: "dbo",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "trip_flow_version",
                schema: "dbo",
                table: "bookings");

            migrationBuilder.AddCheckConstraint(
                name: "CK_booking_exception_type",
                schema: "dbo",
                table: "booking_exceptions",
                sql: "[exception_type] IN ('RENTER_NO_SHOW','OWNER_NO_SHOW','VEHICLE_MISMATCH','COLLATERAL_UNAVAILABLE','VEHICLE_UNAVAILABLE','ELIGIBILITY_FAILED','TRIP_OVERDUE','TRIP_EARLY_END','FALSE_TRIP_STATUS','OTHER')");
        }
    }
}
