using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RanchoVa.Infrastructure.Migrations
{
    /// <summary>
    /// RN-20: el proveedor se identifica por RUT (empresa) o cédula (productor familiar).
    /// Se renombra Rut → Documento en lugar de borrar y crear la columna, para no perder
    /// los datos existentes. Los proveedores que ya existen quedan como empresas (TipoDocumento = Rut).
    /// </summary>
    public partial class ProveedorTipoDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server no permite alterar una columna que forma parte de un índice:
            // se borra el índice y se vuelve a crear al final.
            migrationBuilder.DropIndex(
                name: "IX_Proveedores_Rut",
                table: "Proveedores");

            migrationBuilder.RenameColumn(
                name: "Rut",
                table: "Proveedores",
                newName: "Documento");

            // RUT de 12 dígitos o cédula de 8: deja de ser de largo fijo.
            migrationBuilder.AlterColumn<string>(
                name: "Documento",
                table: "Proveedores",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nchar(12)",
                oldFixedLength: true,
                oldMaxLength: 12);

            // El valor por defecto marca a los proveedores existentes como empresas.
            migrationBuilder.AddColumn<string>(
                name: "TipoDocumento",
                table: "Proveedores",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Rut");

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_Documento",
                table: "Proveedores",
                column: "Documento",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proveedores_Documento",
                table: "Proveedores");

            migrationBuilder.DropColumn(
                name: "TipoDocumento",
                table: "Proveedores");

            migrationBuilder.AlterColumn<string>(
                name: "Documento",
                table: "Proveedores",
                type: "nchar(12)",
                fixedLength: true,
                maxLength: 12,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(12)",
                oldMaxLength: 12);

            migrationBuilder.RenameColumn(
                name: "Documento",
                table: "Proveedores",
                newName: "Rut");

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_Rut",
                table: "Proveedores",
                column: "Rut",
                unique: true);
        }
    }
}
