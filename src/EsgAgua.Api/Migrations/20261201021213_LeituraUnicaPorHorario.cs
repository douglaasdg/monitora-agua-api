using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsgAgua.Api.Migrations
{
    /// <inheritdoc />
    public partial class LeituraUnicaPorHorario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Leituras_ImovelId_DataHora",
                table: "Leituras");

            migrationBuilder.CreateIndex(
                name: "IX_Leituras_ImovelId_DataHora",
                table: "Leituras",
                columns: new[] { "ImovelId", "DataHora" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Leituras_ImovelId_DataHora",
                table: "Leituras");

            migrationBuilder.CreateIndex(
                name: "IX_Leituras_ImovelId_DataHora",
                table: "Leituras",
                columns: new[] { "ImovelId", "DataHora" });
        }
    }
}
