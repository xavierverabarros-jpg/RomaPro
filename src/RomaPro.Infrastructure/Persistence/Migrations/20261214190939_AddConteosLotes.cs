using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConteosLotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ConteoFisicoId",
                table: "MovimientosInventario",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaVencimiento",
                table: "MovimientosInventario",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Lote",
                table: "MovimientosInventario",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroSerie",
                table: "MovimientosInventario",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaVencimiento",
                table: "KardexLineas",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Lote",
                table: "KardexLineas",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroSerie",
                table: "KardexLineas",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConteosFisicos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BodegaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    CerradoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CerradoFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnuladoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AnuladoFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreadoPor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificadoPor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Anulado = table.Column<bool>(type: "bit", nullable: false),
                    FechaAnulacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConteosFisicos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConteosFisicos_Bodegas_BodegaId",
                        column: x => x.BodegaId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConteosFisicosLineas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConteoFisicoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CantidadSistema = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CantidadFisica = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ConteosFisicosLineas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConteosFisicosLineas_Articulos_ArticuloId",
                        column: x => x.ArticuloId,
                        principalTable: "Articulos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConteosFisicosLineas_ConteosFisicos_ConteoFisicoId",
                        column: x => x.ConteoFisicoId,
                        principalTable: "ConteosFisicos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ArticuloId_BodegaId_Lote",
                table: "MovimientosInventario",
                columns: new[] { "ArticuloId", "BodegaId", "Lote" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ConteoFisicoId",
                table: "MovimientosInventario",
                column: "ConteoFisicoId");

            migrationBuilder.CreateIndex(
                name: "IX_KardexLineas_ArticuloId_BodegaId_Lote",
                table: "KardexLineas",
                columns: new[] { "ArticuloId", "BodegaId", "Lote" });

            migrationBuilder.CreateIndex(
                name: "IX_ConteosFisicos_BodegaId_Estado",
                table: "ConteosFisicos",
                columns: new[] { "BodegaId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_ConteosFisicos_Codigo",
                table: "ConteosFisicos",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConteosFisicosLineas_ArticuloId",
                table: "ConteosFisicosLineas",
                column: "ArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_ConteosFisicosLineas_ConteoFisicoId_ArticuloId",
                table: "ConteosFisicosLineas",
                columns: new[] { "ConteoFisicoId", "ArticuloId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConteosFisicosLineas");

            migrationBuilder.DropTable(
                name: "ConteosFisicos");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_ArticuloId_BodegaId_Lote",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_ConteoFisicoId",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_KardexLineas_ArticuloId_BodegaId_Lote",
                table: "KardexLineas");

            migrationBuilder.DropColumn(
                name: "ConteoFisicoId",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "FechaVencimiento",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "Lote",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "NumeroSerie",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "FechaVencimiento",
                table: "KardexLineas");

            migrationBuilder.DropColumn(
                name: "Lote",
                table: "KardexLineas");

            migrationBuilder.DropColumn(
                name: "NumeroSerie",
                table: "KardexLineas");
        }
    }
}
