using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMantenimiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrdenTrabajoId",
                table: "MovimientosInventario",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CategoriasActivo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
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
                    table.PrimaryKey("PK_CategoriasActivo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Activos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    UbicacionFisica = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Criticidad = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaCompra = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CostoCompra = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Fabricante = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Modelo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NumeroSerie = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ResponsableEmpleadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VisibleEnCatalogo = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_Activos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Activos_CategoriasActivo_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "CategoriasActivo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Activos_Empleados_ResponsableEmpleadoId",
                        column: x => x.ResponsableEmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlanesPreventivos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ActivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FrecuenciaTipo = table.Column<int>(type: "int", nullable: false),
                    FrecuenciaValor = table.Column<int>(type: "int", nullable: false),
                    TituloPlantilla = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DescripcionTrabajo = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PrioridadDefault = table.Column<int>(type: "int", nullable: false),
                    ProximaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Vigente = table.Column<bool>(type: "bit", nullable: false),
                    UltimaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_PlanesPreventivos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanesPreventivos_Activos_ActivoId",
                        column: x => x.ActivoId,
                        principalTable: "Activos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenesTrabajo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ActivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Prioridad = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    TecnicoAsignadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlanPreventivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FechaProgramada = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IniciadaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletadaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HorasTrabajo = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CostoExterno = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CostoRepuestos = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IniciadaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CompletadaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CanceladaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CanceladaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoCancelacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ConsumoRegistrado = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_OrdenesTrabajo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrdenesTrabajo_Activos_ActivoId",
                        column: x => x.ActivoId,
                        principalTable: "Activos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenesTrabajo_Empleados_TecnicoAsignadoId",
                        column: x => x.TecnicoAsignadoId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenesTrabajo_PlanesPreventivos_PlanPreventivoId",
                        column: x => x.PlanPreventivoId,
                        principalTable: "PlanesPreventivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenesTrabajoRepuestos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenTrabajoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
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
                    table.PrimaryKey("PK_OrdenesTrabajoRepuestos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrdenesTrabajoRepuestos_Articulos_ArticuloId",
                        column: x => x.ArticuloId,
                        principalTable: "Articulos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenesTrabajoRepuestos_Bodegas_BodegaId",
                        column: x => x.BodegaId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenesTrabajoRepuestos_OrdenesTrabajo_OrdenTrabajoId",
                        column: x => x.OrdenTrabajoId,
                        principalTable: "OrdenesTrabajo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_OrdenTrabajoId",
                table: "MovimientosInventario",
                column: "OrdenTrabajoId");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_CategoriaId_VisibleEnCatalogo",
                table: "Activos",
                columns: new[] { "CategoriaId", "VisibleEnCatalogo" });

            migrationBuilder.CreateIndex(
                name: "IX_Activos_Codigo",
                table: "Activos",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Activos_Estado",
                table: "Activos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Activos_ResponsableEmpleadoId",
                table: "Activos",
                column: "ResponsableEmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasActivo_Nombre",
                table: "CategoriasActivo",
                column: "Nombre",
                unique: true,
                filter: "Anulado = 0");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_ActivoId_Estado",
                table: "OrdenesTrabajo",
                columns: new[] { "ActivoId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_Codigo",
                table: "OrdenesTrabajo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_CompletadaFecha",
                table: "OrdenesTrabajo",
                column: "CompletadaFecha");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_Estado_FechaProgramada",
                table: "OrdenesTrabajo",
                columns: new[] { "Estado", "FechaProgramada" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_PlanPreventivoId",
                table: "OrdenesTrabajo",
                column: "PlanPreventivoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajo_TecnicoAsignadoId",
                table: "OrdenesTrabajo",
                column: "TecnicoAsignadoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajoRepuestos_ArticuloId_BodegaId",
                table: "OrdenesTrabajoRepuestos",
                columns: new[] { "ArticuloId", "BodegaId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajoRepuestos_BodegaId",
                table: "OrdenesTrabajoRepuestos",
                column: "BodegaId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesTrabajoRepuestos_OrdenTrabajoId",
                table: "OrdenesTrabajoRepuestos",
                column: "OrdenTrabajoId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesPreventivos_ActivoId",
                table: "PlanesPreventivos",
                column: "ActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesPreventivos_Nombre",
                table: "PlanesPreventivos",
                column: "Nombre",
                unique: true,
                filter: "Anulado = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesPreventivos_Vigente_ProximaGeneracion",
                table: "PlanesPreventivos",
                columns: new[] { "Vigente", "ProximaGeneracion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrdenesTrabajoRepuestos");

            migrationBuilder.DropTable(
                name: "OrdenesTrabajo");

            migrationBuilder.DropTable(
                name: "PlanesPreventivos");

            migrationBuilder.DropTable(
                name: "Activos");

            migrationBuilder.DropTable(
                name: "CategoriasActivo");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_OrdenTrabajoId",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "OrdenTrabajoId",
                table: "MovimientosInventario");
        }
    }
}
