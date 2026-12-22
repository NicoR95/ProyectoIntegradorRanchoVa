using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-17 Reporte de stock (RF-12): valorización, faltantes y movimientos del período.</summary>
public class ReporteStockTests
{
    private static readonly DateOnly Desde = new(2026, 12, 1);
    private static readonly DateOnly Hasta = new(2026, 12, 31);

    private static T ConId<T>(T entidad, int id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entidad, id);
        return entidad;
    }

    [Fact]
    public void Valoriza_el_stock_y_clasifica_faltantes()
    {
        var banana = ConId(new Producto("FRU-001", "Banana", 1, UnidadMedida.Kg, 89m, 10m), 1);
        banana.SumarStock(20m);
        banana.ActualizarCostoReferencia(50m);

        var agua = ConId(new Producto("BEB-001", "Agua 2 L", 4, UnidadMedida.Unidad, 80m, 6m), 2);
        agua.SumarStock(3m);                // bajo el mínimo de 6

        var yerba = ConId(new Producto("ALM-001", "Yerba 1 kg", 3, UnidadMedida.Unidad, 250m, 2m), 3);
        yerba.DescontarStock(1m);           // negativo (RN-01)

        var totales = new List<TotalMovimiento>
        {
            new(1, TipoMovimiento.Ingreso, 30m),
            new(1, TipoMovimiento.Venta, -8.5m),
            new(1, TipoMovimiento.Merma, -1.5m),
            new(1, TipoMovimiento.AnulacionVenta, 0.5m),
        };

        var reporte = ReporteServicio.Armar([banana, agua, yerba], totales, Desde, Hasta, DateTime.Now);
        var lineaBanana = reporte.Lineas.Single(l => l.ProductoId == 1);

        Assert.Equal(1000m, lineaBanana.ValorCosto);   // 20 kg × $50
        Assert.Equal(1780m, lineaBanana.ValorVenta);   // 20 kg × $89
        Assert.Equal(30m, lineaBanana.Ingresos);
        Assert.Equal(8.5m, lineaBanana.Ventas);
        Assert.Equal(1.5m, lineaBanana.Mermas);
        Assert.Equal(75m, lineaBanana.CostoMermas);    // 1,5 kg × $50
        Assert.Equal("Normal", lineaBanana.Estado);

        Assert.Equal("BajoMinimo", reporte.Lineas.Single(l => l.ProductoId == 2).Estado);
        var lineaYerba = reporte.Lineas.Single(l => l.ProductoId == 3);
        Assert.Equal("Negativo", lineaYerba.Estado);
        Assert.Equal(0m, lineaYerba.ValorVenta);       // el stock negativo no suma valor

        Assert.Equal(3, reporte.Resumen.Productos);
        Assert.Equal(1, reporte.Resumen.BajoMinimo);
        Assert.Equal(1, reporte.Resumen.Negativos);
        Assert.Equal(2, reporte.Resumen.SinCosto);     // agua y yerba sin costo de referencia
        Assert.Equal(75m, reporte.Resumen.CostoMermas);
    }
}
