using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RomaPro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComprasFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NivelFinal",
                table: "Requisiciones",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NivelFinal",
                table: "Requisiciones");
        }
    }
}
