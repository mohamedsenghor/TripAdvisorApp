using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TripAdvisorApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SomeUpdates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "IdReservation",
                keyValue: 1,
                column: "ReservationDate",
                value: new DateTime(2025, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Reservations",
                keyColumn: "IdReservation",
                keyValue: 1,
                column: "ReservationDate",
                value: new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc));
        }
    }
}
