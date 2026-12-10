using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class HizmetBaslangicVerisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Hizmetler",
                columns: new[] { "Id", "Ad", "SureDakika", "Ucret" },
                values: new object[,]
                {
                    { 1, "Muayene", 30, 500m },
                    { 2, "Aşı", 15, 400m },
                    { 3, "Kısırlaştırma", 120, 3500m },
                    { 4, "Diş temizliği", 45, 1500m },
                    { 5, "Tıraş ve bakım", 60, 800m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 5);
        }
    }
}
