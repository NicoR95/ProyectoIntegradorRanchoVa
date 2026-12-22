using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RanchoVa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Sprint6IngresoCajero : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "IngresosMercaderia",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Completo");

            migrationBuilder.AddColumn<bool>(
                name: "SinFactura",
                table: "IngresosMercaderia",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Estado",
                table: "IngresosMercaderia");

            migrationBuilder.DropColumn(
                name: "SinFactura",
                table: "IngresosMercaderia");
        }
    }
}
