using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RanchoVa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Sprint5Ingresos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IngresosMercaderia",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FacturaProveedorId = table.Column<int>(type: "int", nullable: true),
                    TarifaComprador = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngresosMercaderia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IngresosMercaderia_FacturasProveedor_FacturaProveedorId",
                        column: x => x.FacturaProveedorId,
                        principalTable: "FacturasProveedor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresosMercaderia_Proveedores_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresosMercaderia_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TiposEmpaque",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TarifaFlete = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CuentaComoBulto = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposEmpaque", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosStock",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    StockResultante = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IngresoMercaderiaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosStock", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_IngresosMercaderia_IngresoMercaderiaId",
                        column: x => x.IngresoMercaderiaId,
                        principalTable: "IngresosMercaderia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosStock_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LineasIngreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IngresoMercaderiaId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    TipoEmpaqueId = table.Column<int>(type: "int", nullable: true),
                    CantidadEmpaques = table.Column<int>(type: "int", nullable: true),
                    PrecioPorEmpaque = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    Cantidad = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    CostoMercaderia = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    TarifaFleteAplicada = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    TarifaCompradorAplicada = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CostoFlete = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CostoComprador = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    FueraDeRango = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasIngreso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasIngreso_IngresosMercaderia_IngresoMercaderiaId",
                        column: x => x.IngresoMercaderiaId,
                        principalTable: "IngresosMercaderia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LineasIngreso_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LineasIngreso_TiposEmpaque_TipoEmpaqueId",
                        column: x => x.TipoEmpaqueId,
                        principalTable: "TiposEmpaque",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RangosEmpaque",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    TipoEmpaqueId = table.Column<int>(type: "int", nullable: false),
                    PesoMinimo = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    PesoMaximo = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RangosEmpaque", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RangosEmpaque_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RangosEmpaque_TiposEmpaque_TipoEmpaqueId",
                        column: x => x.TipoEmpaqueId,
                        principalTable: "TiposEmpaque",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "TiposEmpaque",
                columns: new[] { "Id", "Activo", "CuentaComoBulto", "Nombre", "TarifaFlete" },
                values: new object[,]
                {
                    { 1, true, true, "Cajón", 0m },
                    { 2, true, true, "Bolsa grande", 0m },
                    { 3, true, false, "Plancha", 0m },
                    { 4, true, false, "Malla", 0m },
                    { 5, true, false, "Bolsa chica", 0m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_IngresosMercaderia_FacturaProveedorId",
                table: "IngresosMercaderia",
                column: "FacturaProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_IngresosMercaderia_Fecha",
                table: "IngresosMercaderia",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_IngresosMercaderia_ProveedorId",
                table: "IngresosMercaderia",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_IngresosMercaderia_UsuarioId",
                table: "IngresosMercaderia",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasIngreso_IngresoMercaderiaId",
                table: "LineasIngreso",
                column: "IngresoMercaderiaId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasIngreso_ProductoId",
                table: "LineasIngreso",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasIngreso_TipoEmpaqueId",
                table: "LineasIngreso",
                column: "TipoEmpaqueId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_IngresoMercaderiaId",
                table: "MovimientosStock",
                column: "IngresoMercaderiaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_ProductoId_Fecha",
                table: "MovimientosStock",
                columns: new[] { "ProductoId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosStock_UsuarioId",
                table: "MovimientosStock",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RangosEmpaque_ProductoId_TipoEmpaqueId",
                table: "RangosEmpaque",
                columns: new[] { "ProductoId", "TipoEmpaqueId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RangosEmpaque_TipoEmpaqueId",
                table: "RangosEmpaque",
                column: "TipoEmpaqueId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposEmpaque_Nombre",
                table: "TiposEmpaque",
                column: "Nombre",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LineasIngreso");

            migrationBuilder.DropTable(
                name: "MovimientosStock");

            migrationBuilder.DropTable(
                name: "RangosEmpaque");

            migrationBuilder.DropTable(
                name: "IngresosMercaderia");

            migrationBuilder.DropTable(
                name: "TiposEmpaque");
        }
    }
}
