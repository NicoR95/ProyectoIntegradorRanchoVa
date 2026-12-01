using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas unitarias de las reglas de negocio del producto (dominio).</summary>
public class ProductoTests
{
    private static Producto Tomate() => new("ver-001", "Tomate perita", 2, UnidadMedida.Kg, 80m, 5m);

    [Fact] // CP-23
    public void Alta_por_kg_queda_con_stock_cero_y_codigo_normalizado()
    {
        var p = Tomate();

        Assert.Equal("VER-001", p.Codigo);
        Assert.Equal(UnidadMedida.Kg, p.Unidad);
        Assert.Equal(0m, p.StockActual);
        Assert.True(p.Activo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Precio_debe_ser_mayor_a_cero(int precio)
    {
        Assert.Throws<ReglaNegocioException>(() => new Producto("X1", "Lechuga", 2, UnidadMedida.Unidad, precio, 0));
    }

    [Fact] // RN-12
    public void Producto_por_unidad_no_admite_cantidades_con_decimales()
    {
        Assert.Throws<ReglaNegocioException>(() => new Producto("X1", "Lechuga", 2, UnidadMedida.Unidad, 55m, 2.5m));
    }

    [Fact] // RN-12
    public void Producto_por_kg_admite_hasta_tres_decimales()
    {
        var p = Tomate();

        p.ValidarCantidad(1.235m); // no lanza
        Assert.Throws<ReglaNegocioException>(() => p.ValidarCantidad(1.2345m));
    }

    [Fact] // RN-03 y CP-09: costo $50 y precio $80 dan 37,5 %
    public void Margen_se_calcula_sobre_el_precio_de_venta()
    {
        var p = Tomate();
        Assert.Null(p.CalcularMargen()); // sin costo de referencia todavía

        p.ActualizarCostoReferencia(50m);

        Assert.Equal(37.5m, p.CalcularMargen());
    }

    [Fact] // CP-25
    public void Desactivar_deja_el_producto_inactivo_y_fuera_de_las_alertas()
    {
        var p = Tomate();

        p.Desactivar();

        Assert.False(p.Activo);
        Assert.False(p.EstaBajoMinimo());
    }

    [Fact]
    public void Producto_activo_sin_stock_queda_bajo_el_minimo()
    {
        Assert.True(Tomate().EstaBajoMinimo());
    }
}
