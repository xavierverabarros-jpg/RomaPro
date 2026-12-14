using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecepcionesOC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RecepcionesOC",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrdenCompraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaRecepcion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DocumentoProveedor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RegistradoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    BodegaDestinoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_RecepcionesOC", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecepcionesOC_Bodegas_BodegaDestinoId",
                        column: x => x.BodegaDestinoId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecepcionesOC_OrdenesCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalTable: "OrdenesCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecepcionesOCLineas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecepcionOCId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequisicionItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CantidadPedida = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CantidadRecibida = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CostoUnitarioReal = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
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
                    table.PrimaryKey("PK_RecepcionesOCLineas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecepcionesOCLineas_RecepcionesOC_RecepcionOCId",
                        column: x => x.RecepcionOCId,
                        principalTable: "RecepcionesOC",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecepcionesOCLineas_RequisicionesItems_RequisicionItemId",
                        column: x => x.RequisicionItemId,
                        principalTable: "RequisicionesItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionesOC_BodegaDestinoId",
                table: "RecepcionesOC",
                column: "BodegaDestinoId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionesOC_Codigo",
                table: "RecepcionesOC",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionesOC_OrdenCompraId_FechaRecepcion",
                table: "RecepcionesOC",
                columns: new[] { "OrdenCompraId", "FechaRecepcion" });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionesOCLineas_RecepcionOCId",
                table: "RecepcionesOCLineas",
                column: "RecepcionOCId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionesOCLineas_RequisicionItemId",
                table: "RecepcionesOCLineas",
                column: "RequisicionItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecepcionesOCLineas");

            migrationBuilder.DropTable(
                name: "RecepcionesOC");
        }
    }
}
