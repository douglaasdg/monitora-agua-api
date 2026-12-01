using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EsgAgua.Api.Migrations
{
    /// <inheritdoc />
    public partial class CriacaoInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Regioes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Regioes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SenhaHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Perfil = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Imoveis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LimiteDiarioLitros = table.Column<double>(type: "float", nullable: false),
                    RegiaoId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Imoveis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Imoveis_Regioes_RegiaoId",
                        column: x => x.RegiaoId,
                        principalTable: "Regioes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Imoveis_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Leituras",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImovelId = table.Column<int>(type: "int", nullable: false),
                    DataHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VolumeLitros = table.Column<double>(type: "float", nullable: false),
                    VazaoLitrosMin = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leituras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Leituras_Imoveis_ImovelId",
                        column: x => x.ImovelId,
                        principalTable: "Imoveis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Alertas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImovelId = table.Column<int>(type: "int", nullable: false),
                    LeituraId = table.Column<long>(type: "bigint", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Severidade = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DataHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Resolvido = table.Column<bool>(type: "bit", nullable: false),
                    ResolvidoEm = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alertas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Alertas_Imoveis_ImovelId",
                        column: x => x.ImovelId,
                        principalTable: "Imoveis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Alertas_Leituras_LeituraId",
                        column: x => x.LeituraId,
                        principalTable: "Leituras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Regioes",
                columns: new[] { "Id", "Latitude", "Longitude", "Nome" },
                values: new object[,]
                {
                    { 1, -23.649999999999999, -46.700000000000003, "São Paulo - Zona Sul" },
                    { 2, -22.9056, -47.0608, "Campinas" }
                });

            migrationBuilder.InsertData(
                table: "Usuarios",
                columns: new[] { "Id", "Email", "Nome", "Perfil", "SenhaHash" },
                values: new object[,]
                {
                    { 1, "admin@esgagua.com", "Administrador", "Admin", "AQAAAAIAAYagAAAAELFLhdpjf8sqq37+Txn4VkrcwfGUcJMsHvigHdQ/TiT2hTUvvbd5pfygAmlGYxTpLg==" },
                    { 2, "morador@esgagua.com", "Ana Morador", "Morador", "AQAAAAIAAYagAAAAEEJ9zC7qiXSyQHloWBbSeZjoalzu0/hXeWDIcJxQPcCaHWCOK6qfkrtjwvmHtD7shw==" },
                    { 3, "empresa@esgagua.com", "Empresa Exemplo", "Morador", "AQAAAAIAAYagAAAAEEJ9zC7qiXSyQHloWBbSeZjoalzu0/hXeWDIcJxQPcCaHWCOK6qfkrtjwvmHtD7shw==" }
                });

            migrationBuilder.InsertData(
                table: "Imoveis",
                columns: new[] { "Id", "LimiteDiarioLitros", "Nome", "RegiaoId", "Tipo", "UsuarioId" },
                values: new object[,]
                {
                    { 1, 600.0, "Casa Jardim Marajoara", 1, "Residencia", 2 },
                    { 2, 400.0, "Apartamento Santo Amaro", 1, "Residencia", 2 },
                    { 3, 2500.0, "Escritório Centro Campinas", 2, "Empresa", 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alertas_ImovelId",
                table: "Alertas",
                column: "ImovelId");

            migrationBuilder.CreateIndex(
                name: "IX_Alertas_LeituraId",
                table: "Alertas",
                column: "LeituraId");

            migrationBuilder.CreateIndex(
                name: "IX_Alertas_Resolvido_DataHora",
                table: "Alertas",
                columns: new[] { "Resolvido", "DataHora" });

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_RegiaoId",
                table: "Imoveis",
                column: "RegiaoId");

            migrationBuilder.CreateIndex(
                name: "IX_Imoveis_UsuarioId",
                table: "Imoveis",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Leituras_ImovelId_DataHora",
                table: "Leituras",
                columns: new[] { "ImovelId", "DataHora" });

            migrationBuilder.CreateIndex(
                name: "IX_Regioes_Nome",
                table: "Regioes",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Alertas");

            migrationBuilder.DropTable(
                name: "Leituras");

            migrationBuilder.DropTable(
                name: "Imoveis");

            migrationBuilder.DropTable(
                name: "Regioes");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
