using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOficios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OficiosSeries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Prefijo = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    UltimoNumero = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_OficiosSeries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OficiosTipos",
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
                    table.PrimaryKey("PK_OficiosTipos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Oficios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SerieId = table.Column<int>(type: "int", nullable: false),
                    TipoOficioId = table.Column<int>(type: "int", nullable: false),
                    Direccion = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Asunto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Destinatario = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Dependencia = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaOficio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RespondeAOficioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResponsableRespuestaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlazoRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RespondidaFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResumenRespuesta = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreadoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    RevisadoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    RevisadoFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ObservacionesRevision = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FirmadoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FirmadoFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmitidoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmitidoFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnuladoPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    AnuladoFecha = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NombreArchivo = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    RutaAlmacenada = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModificadoPor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Anulado = table.Column<bool>(type: "bit", nullable: false),
                    FechaAnulacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Oficios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Oficios_Empleados_ResponsableRespuestaId",
                        column: x => x.ResponsableRespuestaId,
                        principalTable: "Empleados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Oficios_OficiosSeries_SerieId",
                        column: x => x.SerieId,
                        principalTable: "OficiosSeries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Oficios_OficiosTipos_TipoOficioId",
                        column: x => x.TipoOficioId,
                        principalTable: "OficiosTipos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Oficios_Oficios_RespondeAOficioId",
                        column: x => x.RespondeAOficioId,
                        principalTable: "Oficios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_Codigo",
                table: "Oficios",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_Direccion_Estado",
                table: "Oficios",
                columns: new[] { "Direccion", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_Estado_PlazoRespuesta",
                table: "Oficios",
                columns: new[] { "Estado", "PlazoRespuesta" });

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_FechaOficio",
                table: "Oficios",
                column: "FechaOficio");

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_RespondeAOficioId",
                table: "Oficios",
                column: "RespondeAOficioId");

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_ResponsableRespuestaId",
                table: "Oficios",
                column: "ResponsableRespuestaId");

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_SerieId",
                table: "Oficios",
                column: "SerieId");

            migrationBuilder.CreateIndex(
                name: "IX_Oficios_TipoOficioId",
                table: "Oficios",
                column: "TipoOficioId");

            migrationBuilder.CreateIndex(
                name: "IX_OficiosSeries_Nombre",
                table: "OficiosSeries",
                column: "Nombre",
                unique: true,
                filter: "Anulado = 0");

            migrationBuilder.CreateIndex(
                name: "IX_OficiosTipos_Nombre",
                table: "OficiosTipos",
                column: "Nombre",
                unique: true,
                filter: "Anulado = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Oficios");

            migrationBuilder.DropTable(
                name: "OficiosSeries");

            migrationBuilder.DropTable(
                name: "OficiosTipos");
        }
    }
}
