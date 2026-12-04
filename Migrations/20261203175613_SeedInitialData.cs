using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace booking_system.Migrations
{
    /// <inheritdoc />
    public partial class SeedInitialData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "Email", "IsConfirmedOwner", "Name", "PasswordHash", "Role", "Surname" },
                values: new object[,]
                {
                    { 1, "admin@bookingsystem.local", false, "Admin", "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==", "Admin", "System" },
                    { 2, "lukas.owner@bookingsystem.local", true, "Lukas", "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==", "Owner", "Kazlauskas" },
                    { 3, "austeja.pending@bookingsystem.local", false, "Austeja", "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==", "Owner", "Jankauskaite" },
                    { 4, "tomas.guest@bookingsystem.local", false, "Tomas", "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==", "Guest", "Petrauskas" }
                });

            migrationBuilder.InsertData(
                table: "Properties",
                columns: new[] { "Id", "Address", "CityId", "CreatedAt", "Description", "IsApproved", "MaxGuests", "OwnerId", "PricePerNight", "Title" },
                values: new object[,]
                {
                    { 1, "Pilies g. 14", 1, new DateTime(2026, 12, 3, 17, 56, 13, 50, DateTimeKind.Utc).AddTicks(6690), "Bright apartment near Vilnius Cathedral Square with fast Wi-Fi.", true, 4, 2, 75.00m, "Old Town Loft" },
                    { 2, "Laisves al. 42", 2, new DateTime(2026, 12, 3, 17, 56, 13, 50, DateTimeKind.Utc).AddTicks(6700), "Modern studio in central Kaunas within walking distance of cafes.", true, 2, 2, 55.00m, "Laisves Avenue Studio" },
                    { 3, "H. Manto g. 28", 3, new DateTime(2026, 12, 3, 17, 56, 13, 50, DateTimeKind.Utc).AddTicks(6700), "Cozy coastal flat in Klaipeda near the ferry terminal.", false, 3, 2, 65.00m, "Baltic Sea Apartment" }
                });

            migrationBuilder.InsertData(
                table: "Bookings",
                columns: new[] { "Id", "CheckInDate", "CheckOutDate", "CreatedAt", "GuestId", "GuestsCount", "PropertyId", "Status", "TotalPrice" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 13, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 1, 10, 0, 0, 0, DateTimeKind.Utc), 4, 2, 1, "Completed", 225.00m },
                    { 2, new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 17, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 2, 14, 30, 0, 0, DateTimeKind.Utc), 4, 2, 2, "Confirmed", 110.00m }
                });

            migrationBuilder.InsertData(
                table: "Reviews",
                columns: new[] { "Id", "BookingId", "Comment", "CreatedAt", "PropertyId", "Rating", "ReviewerId" },
                values: new object[] { 1, 1, "Great location and super clean apartment.", new DateTime(2026, 10, 14, 9, 15, 0, 0, DateTimeKind.Utc), 1, 5, 4 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2);
        }
    }
}
