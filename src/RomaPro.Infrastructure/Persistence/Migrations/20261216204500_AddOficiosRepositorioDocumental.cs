using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOficiosRepositorioDocumental : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NombreArchivo",
                table: "Oficios");

            migrationBuilder.DropColumn(
                name: "RutaAlmacenada",
                table: "Oficios");

            migrationBuilder.DropColumn(
                name: "TamanoBytes",
                table: "Oficios");

            migrationBuilder.CreateTable(
                name: "OficiosBitacora",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OficioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Evento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OficiosBitacora", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OficiosBitacora_Oficios_OficioId",
                        column: x => x.OficioId,
                        principalTable: "Oficios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OficiosDocumentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OficioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    EstadoFirma = table.Column<int>(type: "int", nullable: false),
                    Firmante = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NombreOriginal = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    RutaAlmacenada = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    SubidoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SubidoFecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificadoPor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Anulado = table.Column<bool>(type: "bit", nullable: false),
                    AnuladoPor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaAnulacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OficiosDocumentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OficiosDocumentos_Oficios_OficioId",
                        column: x => x.OficioId,
                        principalTable: "Oficios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OficiosBitacora_OficioId_Fecha",
                table: "OficiosBitacora",
                columns: new[] { "OficioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_OficiosDocumentos_HashSha256",
                table: "OficiosDocumentos",
                column: "HashSha256");

            migrationBuilder.CreateIndex(
                name: "IX_OficiosDocumentos_OficioId_Estado",
                table: "OficiosDocumentos",
                columns: new[] { "OficioId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OficiosDocumentos_OficioId_Version",
                table: "OficiosDocumentos",
                columns: new[] { "OficioId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OficiosBitacora");

            migrationBuilder.DropTable(
                name: "OficiosDocumentos");

            migrationBuilder.AddColumn<string>(
                name: "NombreArchivo",
                table: "Oficios",
                type: "nvarchar(260)",
                maxLength: 260,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RutaAlmacenada",
                table: "Oficios",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TamanoBytes",
                table: "Oficios",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }
    }
}
