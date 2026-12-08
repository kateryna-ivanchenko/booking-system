using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace booking_system.Migrations
{
    /// <inheritdoc />
    public partial class AddRefreshTokenToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRefreshTokenRevoked",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RefreshToken",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefreshTokenExpiresAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 5, 12, 14, 57, 243, DateTimeKind.Utc).AddTicks(3060));

            migrationBuilder.UpdateData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 5, 12, 14, 57, 243, DateTimeKind.Utc).AddTicks(3060));

            migrationBuilder.UpdateData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 5, 12, 14, 57, 243, DateTimeKind.Utc).AddTicks(3060));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "IsRefreshTokenRevoked", "PasswordHash", "RefreshToken", "RefreshTokenExpiresAt" },
                values: new object[] { false, "AQAAAAIAAYagAAAAEPs9AC4kIbl0PfngZGEL3IzcirYAmuMHDO2uIFi8ODdLY/WP5KLzS5SO0ixfhu5Z4w==", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "IsRefreshTokenRevoked", "PasswordHash", "RefreshToken", "RefreshTokenExpiresAt" },
                values: new object[] { false, "AQAAAAIAAYagAAAAEPs9AC4kIbl0PfngZGEL3IzcirYAmuMHDO2uIFi8ODdLY/WP5KLzS5SO0ixfhu5Z4w==", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "IsRefreshTokenRevoked", "PasswordHash", "RefreshToken", "RefreshTokenExpiresAt" },
                values: new object[] { false, "AQAAAAIAAYagAAAAEPs9AC4kIbl0PfngZGEL3IzcirYAmuMHDO2uIFi8ODdLY/WP5KLzS5SO0ixfhu5Z4w==", null, null });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "IsRefreshTokenRevoked", "PasswordHash", "RefreshToken", "RefreshTokenExpiresAt" },
                values: new object[] { false, "AQAAAAIAAYagAAAAEPs9AC4kIbl0PfngZGEL3IzcirYAmuMHDO2uIFi8ODdLY/WP5KLzS5SO0ixfhu5Z4w==", null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRefreshTokenRevoked",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RefreshToken",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RefreshTokenExpiresAt",
                table: "Users");

            migrationBuilder.UpdateData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 3, 17, 56, 13, 50, DateTimeKind.Utc).AddTicks(6690));

            migrationBuilder.UpdateData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 3, 17, 56, 13, 50, DateTimeKind.Utc).AddTicks(6700));

            migrationBuilder.UpdateData(
                table: "Properties",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2026, 12, 3, 17, 56, 13, 50, DateTimeKind.Utc).AddTicks(6700));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEKw8m0V+9f7v8H0p5xR2nQ1zL4mJ6cT9vB3wY7kN2pS5dF8gH1jK4lM6nP8qR0t==");
        }
    }
}
