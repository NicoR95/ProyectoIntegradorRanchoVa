using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-12 Alertas de stock mínimo (RF-09).</summary>
public class AlertasStockTests
{
    private static Producto Crear(int id, string nombre, decimal minimo, decimal stock)
    {
        var p = new Producto($"P-{id:000}", nombre, 1, UnidadMedida.Kg, 100m, minimo);
        typeof(Producto).GetProperty("Id")!.SetValue(p, id);
        if (stock > 0) p.SumarStock(stock);
        if (stock < 0) p.DescontarStock(-stock);
        return p;
    }

    [Fact]
    public void Lista_solo_los_que_estan_bajo_el_minimo_ordenados_por_urgencia()
    {
        var productos = new[]
        {
            Crear(1, "Banana", 10m, 25m),   // normal: no aparece
            Crear(2, "Limón", 10m, 8m),     // bajo, al 80 %
            Crear(3, "Papa", 20m, 2m),      // bajo, al 10 %
            Crear(4, "Tomate", 5m, 0m),     // sin stock
            Crear(5, "Zapallo", 4m, -1.5m), // negativo (RN-01)
            Crear(6, "Ajo", 0m, 0m),        // sin mínimo definido: no aparece
        };

        var alertas = StockServicio.ArmarAlertas(productos);

        Assert.Equal(new[] { "Zapallo", "Tomate", "Papa", "Limón" }, alertas.Select(a => a.Nombre));
        Assert.Equal(new[] { "Negativo", "SinStock", "Bajo", "Bajo" }, alertas.Select(a => a.Nivel));
        Assert.Equal(5.5m, alertas[0].Faltante); // 4 − (−1,5)
        Assert.Equal(18m, alertas[2].Faltante);
    }
}
