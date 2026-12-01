using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionesCompras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nivel1HastaMonto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Nivel2HastaMonto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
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
                    table.PrimaryKey("PK_ConfiguracionesCompras", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Requisiciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: false),
                    AsociadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SolicitantePor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SolicitanteUsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FechaRequerida = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Justificacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    MontoTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    RutaAlmacenada = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    NivelActual = table.Column<int>(type: "int", nullable: false),
                    AprobadaPorNivel1Por = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AprobadaPorNivel1Fecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AprobadaPorNivel2Por = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AprobadaPorNivel2Fecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AprobadaPorNivel3Por = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AprobadaPorNivel3Fecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RechazadaEnNivel = table.Column<int>(type: "int", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_Requisiciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Requisiciones_Areas_AreaId",
                        column: x => x.AreaId,
                        principalTable: "Areas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Requisiciones_Asociados_AsociadoId",
                        column: x => x.AsociadoId,
                        principalTable: "Asociados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenesCompra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequisicionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsociadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaOrden = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MontoTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EnviadaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EnviadaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecibidaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    RecibidaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnuladaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AnuladaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_OrdenesCompra", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrdenesCompra_Asociados_AsociadoId",
                        column: x => x.AsociadoId,
                        principalTable: "Asociados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenesCompra_Requisiciones_RequisicionId",
                        column: x => x.RequisicionId,
                        principalTable: "Requisiciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RequisicionesItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequisicionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PrecioUnitarioEstimado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_RequisicionesItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RequisicionesItems_Requisiciones_RequisicionId",
                        column: x => x.RequisicionId,
                        principalTable: "Requisiciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesCompras_Nombre",
                table: "ConfiguracionesCompras",
                column: "Nombre",
                unique: true,
                filter: "Anulado = 0");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesCompra_AsociadoId_Estado",
                table: "OrdenesCompra",
                columns: new[] { "AsociadoId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesCompra_Codigo",
                table: "OrdenesCompra",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesCompra_Estado_FechaOrden",
                table: "OrdenesCompra",
                columns: new[] { "Estado", "FechaOrden" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesCompra_RequisicionId",
                table: "OrdenesCompra",
                column: "RequisicionId",
                unique: true,
                filter: "Anulado = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Requisiciones_AreaId_Estado",
                table: "Requisiciones",
                columns: new[] { "AreaId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Requisiciones_AsociadoId_Estado",
                table: "Requisiciones",
                columns: new[] { "AsociadoId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Requisiciones_Codigo",
                table: "Requisiciones",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Requisiciones_Estado_NivelActual",
                table: "Requisiciones",
                columns: new[] { "Estado", "NivelActual" });

            migrationBuilder.CreateIndex(
                name: "IX_Requisiciones_SolicitanteUsuarioId_Estado",
                table: "Requisiciones",
                columns: new[] { "SolicitanteUsuarioId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_RequisicionesItems_RequisicionId_Orden",
                table: "RequisicionesItems",
                columns: new[] { "RequisicionId", "Orden" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionesCompras");

            migrationBuilder.DropTable(
                name: "OrdenesCompra");

            migrationBuilder.DropTable(
                name: "RequisicionesItems");

            migrationBuilder.DropTable(
                name: "Requisiciones");
        }
    }
}
