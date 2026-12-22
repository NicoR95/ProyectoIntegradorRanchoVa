using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RanchoVa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Sprint6Stock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PesoPromedioPieza",
                table: "Productos",
                type: "decimal(8,3)",
                precision: 8,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Motivo",
                table: "MovimientosStock",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Piezas",
                table: "MovimientosStock",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Turno",
                table: "MovimientosStock",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_Tipo_Fecha",
                table: "MovimientosStock",
                columns: new[] { "Tipo", "Fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovimientosStock_Tipo_Fecha",
                table: "MovimientosStock");

            migrationBuilder.DropColumn(
                name: "PesoPromedioPieza",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "Motivo",
                table: "MovimientosStock");

            migrationBuilder.DropColumn(
                name: "Piezas",
                table: "MovimientosStock");

            migrationBuilder.DropColumn(
                name: "Turno",
                table: "MovimientosStock");
        }
    }
}
