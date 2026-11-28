using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppWeb.Migrations
{
    /// <inheritdoc />
    public partial class AgregarRestriccionesIntegridadDatos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "estado",
                table: "OrdenesCompra",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Venta_Total_NoNegativo",
                table: "Ventas",
                sql: "[total] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_correo",
                table: "Usuarios",
                column: "correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_ruc",
                table: "Proveedores",
                column: "ruc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Productos_codigoBarras",
                table: "Productos",
                column: "codigoBarras",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_Precios_NoNegativos",
                table: "Productos",
                sql: "[precioCosto] >= 0 AND [precioVenta] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_StockActual_NoNegativo",
                table: "Productos",
                sql: "[stockActual] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Pago_MontoRecibido_Positivo",
                table: "Pagos",
                sql: "[montoRecibido] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenCompra_Total_NoNegativo",
                table: "OrdenesCompra",
                sql: "[total] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleVenta_Cantidad_Positiva",
                table: "DetalleVentas",
                sql: "[cantidad] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobantes_serie_numero",
                table: "Comprobantes",
                columns: new[] { "serie", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_numeroDocumento",
                table: "Clientes",
                column: "numeroDocumento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_nombre",
                table: "Categorias",
                column: "nombre",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Venta_Total_NoNegativo",
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_correo",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Proveedores_ruc",
                table: "Proveedores");

            migrationBuilder.DropIndex(
                name: "IX_Productos_codigoBarras",
                table: "Productos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Producto_Precios_NoNegativos",
                table: "Productos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Producto_StockActual_NoNegativo",
                table: "Productos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Pago_MontoRecibido_Positivo",
                table: "Pagos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenCompra_Total_NoNegativo",
                table: "OrdenesCompra");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DetalleVenta_Cantidad_Positiva",
                table: "DetalleVentas");

            migrationBuilder.DropIndex(
                name: "IX_Comprobantes_serie_numero",
                table: "Comprobantes");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_numeroDocumento",
                table: "Clientes");

            migrationBuilder.DropIndex(
                name: "IX_Categorias_nombre",
                table: "Categorias");

            migrationBuilder.AlterColumn<string>(
                name: "estado",
                table: "OrdenesCompra",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);
        }
    }
}
