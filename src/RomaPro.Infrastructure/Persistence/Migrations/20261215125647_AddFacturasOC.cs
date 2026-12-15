using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFacturasOC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FacturasOC",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrdenCompraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroFactura = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaFactura = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MontoFacturado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CondicionPago = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    MontoOC = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    MontoRecibidoValorizado = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Diferencia = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ComentarioConciliacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ConciliadaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConciliadaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnuladaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AnuladaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NombreArchivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    RutaAlmacenada = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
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
                    table.PrimaryKey("PK_FacturasOC", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacturasOC_OrdenesCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalTable: "OrdenesCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FacturasOC_Codigo",
                table: "FacturasOC",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacturasOC_Estado_FechaFactura",
                table: "FacturasOC",
                columns: new[] { "Estado", "FechaFactura" });

            migrationBuilder.CreateIndex(
                name: "IX_FacturasOC_OrdenCompraId_NumeroFactura",
                table: "FacturasOC",
                columns: new[] { "OrdenCompraId", "NumeroFactura" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FacturasOC");
        }
    }
}
