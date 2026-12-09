using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SIMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedDefaultRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Rooms",
                columns: new[] { "Id", "Building", "Capacity", "IsActive", "RoomName" },
                values: new object[,]
                {
                    { 1, "London", 30, true, "London 01" },
                    { 2, "London", 30, true, "London 02" },
                    { 3, "London", 30, true, "London 03" },
                    { 4, "London", 30, true, "London 04" },
                    { 5, "London", 30, true, "London 05" },
                    { 6, "Manchester", 30, true, "Manchester 01" },
                    { 7, "Manchester", 30, true, "Manchester 02" },
                    { 8, "Manchester", 30, true, "Manchester 03" },
                    { 9, "Manchester", 30, true, "Manchester 04" },
                    { 10, "Manchester", 30, true, "Manchester 05" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 10);
        }
    }
}
