using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-17 Generar reporte de stock (RF-12): existencias valorizadas, faltantes (bajo mínimo o negativos)
/// y movimientos del período (ingresos, ventas, mermas, ajustes y anulaciones), solo para el Administrador.
/// </summary>
public sealed class ReporteServicio(IProductoRepositorio productos, IMovimientoStockRepositorio movimientos)
{
    public const int DiasMaximos = 366;

    public async Task<ReporteStockDto> StockAsync(DateOnly? desde, DateOnly? hasta, int? categoriaId, bool incluirInactivos, CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Now);
        var fin = hasta ?? hoy;
        var inicio = desde ?? new DateOnly(fin.Year, fin.Month, 1); // por defecto, el mes en curso
        if (inicio > fin)
            throw new ReglaNegocioException("La fecha «desde» no puede ser posterior a «hasta».");
        if (fin.DayNumber - inicio.DayNumber > DiasMaximos)
            throw new ReglaNegocioException($"El período del reporte puede abarcar hasta {DiasMaximos} días.");

        var lista = await productos.BuscarAsync(null, categoriaId, incluirInactivos, ct);
        var totales = await movimientos.TotalesPorProductoAsync(inicio, fin, ct);
        return Armar(lista, totales, inicio, fin, DateTime.Now);
    }

    /// <summary>Cálculo puro del reporte (se prueba sin base de datos).</summary>
    public static ReporteStockDto Armar(IEnumerable<Producto> lista, IEnumerable<TotalMovimiento> totales, DateOnly desde, DateOnly hasta, DateTime generado)
    {
        var porProducto = totales.GroupBy(t => t.ProductoId).ToDictionary(g => g.Key, g => g.ToDictionary(t => t.Tipo, t => t.Cantidad));

        var lineas = lista
            .OrderBy(p => p.Categoria?.Nombre).ThenBy(p => p.Nombre)
            .Select(p =>
            {
                porProducto.TryGetValue(p.Id, out var mov);
                decimal Total(TipoMovimiento tipo) => mov is not null && mov.TryGetValue(tipo, out var c) ? c : 0m;

                var costo = p.CostoReferencia;
                var existencia = Math.Max(p.StockActual, 0m); // el stock negativo no suma valor
                var mermas = Math.Abs(Total(TipoMovimiento.Merma));
                return new LineaReporteStockDto(
                    p.Id, p.Codigo, p.Nombre, p.Categoria?.Nombre ?? string.Empty, p.Unidad, p.Activo,
                    p.StockActual, p.StockMinimo, costo, p.PrecioVenta,
                    ValorCosto: decimal.Round(existencia * (costo ?? 0m), 2),
                    ValorVenta: decimal.Round(existencia * p.PrecioVenta, 2),
                    Ingresos: Total(TipoMovimiento.Ingreso),
                    Ventas: Math.Abs(Total(TipoMovimiento.Venta)),
                    Mermas: mermas,
                    Ajustes: Total(TipoMovimiento.Ajuste),
                    Anulaciones: Total(TipoMovimiento.AnulacionVenta),
                    CostoMermas: decimal.Round(mermas * (costo ?? 0m), 2),
                    Estado: EstadoDe(p));
            })
            .ToList();

        var resumen = new ResumenStockDto(
            lineas.Count,
            lineas.Sum(l => l.ValorCosto),
            lineas.Sum(l => l.ValorVenta),
            lineas.Count(l => l.Estado == "BajoMinimo"),
            lineas.Count(l => l.Estado == "Negativo"),
            lineas.Count(l => l.CostoReferencia is null),
            lineas.Sum(l => l.CostoMermas));

        return new ReporteStockDto(desde, hasta, generado, resumen, lineas);
    }

    /// <summary>Negativo (RN-01, para revisar) › bajo el mínimo (RF-09) › normal.</summary>
    private static string EstadoDe(Producto p) =>
        p.StockActual < 0 ? "Negativo" : p.StockActual < p.StockMinimo ? "BajoMinimo" : "Normal";
}
