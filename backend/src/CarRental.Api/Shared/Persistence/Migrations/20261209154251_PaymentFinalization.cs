using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaymentFinalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                schema: "dbo",
                table: "refunds",
                type: "datetimeoffset",
                nullable: true);

            // Legacy refunds have no creation timestamp. Use the earliest available
            // refund attempt, completion time, or cancellation/transaction evidence.
            // These values are historical estimates, not newly observed creation times.
            migrationBuilder.Sql("""
                UPDATE r
                SET created_at = COALESCE(a.first_attempt, r.refunded_at,
                    CASE WHEN c.cancelled_at > t.created_at THEN c.cancelled_at ELSE t.created_at END)
                FROM dbo.refunds AS r
                INNER JOIN dbo.payment_transactions AS t ON t.id = r.transaction_id
                LEFT JOIN dbo.booking_cancellations AS c ON c.id = r.cancellation_id
                OUTER APPLY (
                    SELECT MIN(ra.requested_at) AS first_attempt
                    FROM dbo.refund_attempts AS ra WHERE ra.refund_id = r.id
                ) AS a;
                IF EXISTS (SELECT 1 FROM dbo.refunds WHERE created_at IS NULL
                    OR created_at = CONVERT(datetimeoffset, '0001-01-01T00:00:00+00:00'))
                    THROW 51001, 'Refund timestamp backfill failed: inspect legacy refund evidence.', 1;
                """);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "created_at",
                schema: "dbo",
                table: "refunds",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_cancellation_settlements_booking_cancellations_cancellation_id",
                schema: "dbo",
                table: "cancellation_settlements",
                column: "cancellation_id",
                principalSchema: "dbo",
                principalTable: "booking_cancellations",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_cancellation_settlements_bookings_booking_id",
                schema: "dbo",
                table: "cancellation_settlements",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_owner_settlement_entries_bookings_booking_id",
                schema: "dbo",
                table: "owner_settlement_entries",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_owner_settlements_bookings_booking_id",
                schema: "dbo",
                table: "owner_settlements",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_applications_bookings_booking_id",
                schema: "dbo",
                table: "payment_applications",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_audit_history_bookings_booking_id",
                schema: "dbo",
                table: "payment_audit_history",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_sessions_bookings_booking_id",
                schema: "dbo",
                table: "payment_sessions",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_transactions_bookings_booking_id",
                schema: "dbo",
                table: "payment_transactions",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_bookings_booking_id",
                schema: "dbo",
                table: "payments",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_refunds_booking_cancellations_cancellation_id",
                schema: "dbo",
                table: "refunds",
                column: "cancellation_id",
                principalSchema: "dbo",
                principalTable: "booking_cancellations",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_refunds_bookings_booking_id",
                schema: "dbo",
                table: "refunds",
                column: "booking_id",
                principalSchema: "dbo",
                principalTable: "bookings",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_cancellation_settlements_booking_cancellations_cancellation_id",
                schema: "dbo",
                table: "cancellation_settlements");

            migrationBuilder.DropForeignKey(
                name: "FK_cancellation_settlements_bookings_booking_id",
                schema: "dbo",
                table: "cancellation_settlements");

            migrationBuilder.DropForeignKey(
                name: "FK_owner_settlement_entries_bookings_booking_id",
                schema: "dbo",
                table: "owner_settlement_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_owner_settlements_bookings_booking_id",
                schema: "dbo",
                table: "owner_settlements");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_applications_bookings_booking_id",
                schema: "dbo",
                table: "payment_applications");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_audit_history_bookings_booking_id",
                schema: "dbo",
                table: "payment_audit_history");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_sessions_bookings_booking_id",
                schema: "dbo",
                table: "payment_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_transactions_bookings_booking_id",
                schema: "dbo",
                table: "payment_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_bookings_booking_id",
                schema: "dbo",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_refunds_booking_cancellations_cancellation_id",
                schema: "dbo",
                table: "refunds");

            migrationBuilder.DropForeignKey(
                name: "FK_refunds_bookings_booking_id",
                schema: "dbo",
                table: "refunds");

            migrationBuilder.DropColumn(
                name: "created_at",
                schema: "dbo",
                table: "refunds");
        }
    }
}
