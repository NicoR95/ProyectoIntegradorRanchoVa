using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RanchoVa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Sprint6Descuentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DescuentoId",
                table: "LineasVenta",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescuentoNombre",
                table: "LineasVenta",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ImporteDescuento",
                table: "LineasVenta",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeDescuento",
                table: "LineasVenta",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ConvenioId",
                table: "Clientes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Clientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaNacimiento",
                table: "Clientes",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Descuentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Porcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: true),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    Dias = table.Column<int>(type: "int", nullable: false),
                    VigenteDesde = table.Column<DateOnly>(type: "date", nullable: true),
                    VigenteHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    UsosMaximos = table.Column<int>(type: "int", nullable: true),
                    Usos = table.Column<int>(type: "int", nullable: false),
                    SoloClientes = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Descuentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Descuentos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Descuentos_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Descuentos_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LineasVenta_DescuentoId",
                table: "LineasVenta",
                column: "DescuentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_ConvenioId",
                table: "Clientes",
                column: "ConvenioId");

            migrationBuilder.CreateIndex(
                name: "IX_Descuentos_CategoriaId",
                table: "Descuentos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Descuentos_ClienteId",
                table: "Descuentos",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Descuentos_Codigo",
                table: "Descuentos",
                column: "Codigo",
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Descuentos_ProductoId",
                table: "Descuentos",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_Descuentos_Tipo_Activo",
                table: "Descuentos",
                columns: new[] { "Tipo", "Activo" });

            migrationBuilder.AddForeignKey(
                name: "FK_Clientes_Descuentos_ConvenioId",
                table: "Clientes",
                column: "ConvenioId",
                principalTable: "Descuentos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LineasVenta_Descuentos_DescuentoId",
                table: "LineasVenta",
                column: "DescuentoId",
                principalTable: "Descuentos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clientes_Descuentos_ConvenioId",
                table: "Clientes");

            migrationBuilder.DropForeignKey(
                name: "FK_LineasVenta_Descuentos_DescuentoId",
                table: "LineasVenta");

            migrationBuilder.DropTable(
                name: "Descuentos");

            migrationBuilder.DropIndex(
                name: "IX_LineasVenta_DescuentoId",
                table: "LineasVenta");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_ConvenioId",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "DescuentoId",
                table: "LineasVenta");

            migrationBuilder.DropColumn(
                name: "DescuentoNombre",
                table: "LineasVenta");

            migrationBuilder.DropColumn(
                name: "ImporteDescuento",
                table: "LineasVenta");

            migrationBuilder.DropColumn(
                name: "PorcentajeDescuento",
                table: "LineasVenta");

            migrationBuilder.DropColumn(
                name: "ConvenioId",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "FechaNacimiento",
                table: "Clientes");
        }
    }
}
