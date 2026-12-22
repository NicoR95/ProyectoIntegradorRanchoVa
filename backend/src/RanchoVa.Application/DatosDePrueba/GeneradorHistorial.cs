using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.DatosDePrueba;

/// <summary>
/// Genera un historial ficticio pero coherente para demostraciones y para la corrección: proveedores,
/// ingresos de mercadería, una caja por día con sus ventas, mermas, algunas salidas de caja y anulaciones.
/// Usa las mismas reglas del dominio que la aplicación (stock, costos, arqueo), así los reportes cierran.
/// Solo corre si la base no tiene ventas, y con una semilla fija: dos generaciones dan el mismo resultado.
/// </summary>
public sealed class GeneradorHistorial(
    IProductoRepositorio productos,
    IProveedorRepositorio proveedores,
    IIngresoMercaderiaRepositorio ingresos,
    ICajaRepositorio cajas,
    IVentaRepositorio ventas,
    IMovimientoStockRepositorio movimientos,
    IUsuarioRepositorio usuarios,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    private readonly Random _azar = new(2026);

    public record Resultado(int Dias, int Ventas, int Ingresos, int Mermas, int Anulaciones);

    /// <summary>Genera <paramref name="dias"/> días hasta ayer. Devuelve null si ya había ventas.</summary>
    public async Task<Resultado?> GenerarAsync(int dias, CancellationToken ct)
    {
        if (dias <= 0 || (await cajas.ListarAsync(1, ct)).Count > 0)
            return null;

        var admin = (await usuarios.ListarAsync(ct)).FirstOrDefault(u => u.Rol == Rol.Administrador && u.Activo)
            ?? throw new InvalidOperationException("Falta el Administrador inicial.");
        var cajero = await usuarios.ObtenerPorNombreUsuarioAsync(DatosDePruebaServicio.UsuarioCajero, ct) ?? admin;

        var catalogo = (await productos.BuscarAsync(null, null, false, ct)).ToDictionary(p => p.Id);
        if (catalogo.Count == 0)
            return null;

        var (mercado, distribuidora, productor) = await ProveedoresAsync(ct);

        int cantVentas = 0, cantIngresos = 0, cantMermas = 0, cantAnuladas = 0;
        var hoy = DateTime.Today;

        for (var d = dias; d >= 1; d--)
        {
            var dia = hoy.AddDays(-d);
            if (dia.DayOfWeek == DayOfWeek.Sunday && _azar.NextDouble() < 0.5)
                continue; // algunos domingos el local no abre

            // 1) Reposición a la mañana: lo que está cerca del mínimo
            cantIngresos += await ReponerAsync(catalogo, dia, mercado, distribuidora, productor, admin.Id, ct);

            // 2) Caja del día
            var caja = new Caja(2000m, cajero.Id, dia.AddHours(8).AddMinutes(_azar.Next(0, 20)));
            cajas.Agregar(caja);
            await unidadDeTrabajo.GuardarAsync(ct);

            var esFinDeSemana = dia.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
            var ventasDelDia = _azar.Next(esFinDeSemana ? 28 : 16, esFinDeSemana ? 45 : 30);
            var hechas = new List<Venta>();
            for (var v = 0; v < ventasDelDia; v++)
            {
                var hora = dia.AddHours(8.5 + 11.0 * v / ventasDelDia).AddMinutes(_azar.Next(0, 15));
                var (venta, medio, entregado) = ArmarVenta(caja, cajero.Id, catalogo, hora);
                foreach (var m in venta.Confirmar(medio, entregado, catalogo))
                    movimientos.Agregar(m);
                ventas.Agregar(venta);
                hechas.Add(venta);
            }
            cantVentas += hechas.Count;
            await unidadDeTrabajo.GuardarAsync(ct);

            // 3) Mermas en el turno de cierre (frutas y verduras)
            foreach (var p in catalogo.Values.Where(EsFresco).Where(_ => _azar.NextDouble() < 0.12))
            {
                var cantidad = p.Unidad == UnidadMedida.Kg ? decimal.Round((decimal)(_azar.NextDouble() * 1.5 + 0.2), 3) : 1m;
                movimientos.Agregar(p.RegistrarMerma(cantidad, null, TurnoReposicion.Cierre,
                    _azar.NextDouble() < 0.8 ? MotivoMerma.Deterioro : MotivoMerma.Rotura, null, cajero.Id, dia.AddHours(19.5)));
                cantMermas++;
            }

            // 4) Alguna salida de caja y, cada tanto, una anulación
            if (_azar.NextDouble() < 0.35)
                cajas.AgregarSalida(new SalidaCaja(caja, CategoriaSalida.Gasto, Elegir("Hielo", "Bolsas", "Artículos de limpieza", "Flete del mercado"),
                    _azar.Next(2, 9) * 100m, cajero.Id, dia.AddHours(13)));
            if (hechas.Count > 5 && _azar.NextDouble() < 0.15)
            {
                var anular = hechas[_azar.Next(hechas.Count)];
                var conProductos = await ventas.ObtenerParaModificarAsync(anular.Id, ct);
                if (conProductos is not null)
                {
                    foreach (var m in conProductos.Anular(caja, admin.Id, "Cobro duplicado (dato de demostración)", dia.AddHours(18)))
                        movimientos.Agregar(m);
                    cantAnuladas++;
                }
            }

            // 5) Cierre con arqueo (a veces con una diferencia chica)
            await unidadDeTrabajo.GuardarAsync(ct);
            var totales = await cajas.TotalesAsync(caja.Id, ct);
            var esperado = caja.CalcularEfectivoEsperado(totales.EfectivoNeto);
            var diferencia = _azar.NextDouble() < 0.2 ? _azar.Next(-3, 3) * 10m : 0m;
            caja.Cerrar(totales.EfectivoNeto, esperado + diferencia, diferencia == 0 ? null : "Diferencia de cambio", cajero.Id, dia.AddHours(20));
            await unidadDeTrabajo.GuardarAsync(ct);
        }

        // Reposición final para que el día de hoy arranque con stock (dejando algunos bajo el mínimo para las alertas)
        cantIngresos += await ReponerAsync(catalogo, hoy, mercado, distribuidora, productor, admin.Id, ct, dejarAlgunosBajos: true);

        return new Resultado(dias, cantVentas, cantIngresos, cantMermas, cantAnuladas);
    }

    private async Task<(Proveedor Mercado, Proveedor Distribuidora, Proveedor Productor)> ProveedoresAsync(CancellationToken ct)
    {
        var existentes = await proveedores.ListarAsync(null, false, ct);
        async Task<Proveedor> ObtenerOCrear(string nombre, string documento, string telefono, TipoDocumento tipo)
        {
            var p = existentes.FirstOrDefault(x => x.Nombre == nombre);
            if (p is not null)
                return p;
            p = new Proveedor(nombre, documento, telefono, tipo);
            proveedores.Agregar(p);
            await unidadDeTrabajo.GuardarAsync(ct);
            return p;
        }

        return (await ObtenerOCrear("Puesto 14 · Mercado Agrícola (UAM)", "210003270017", "099 123 456", TipoDocumento.Rut),
                await ObtenerOCrear("Distribuidora del Este", "211234560019", "4372 1234", TipoDocumento.Rut),
                await ObtenerOCrear("Familia Rodríguez (productores)", "1.234.567-2", "098 765 432", TipoDocumento.Cedula));
    }

    /// <summary>Un ingreso por proveedor con lo que está por debajo del doble del mínimo.</summary>
    private async Task<int> ReponerAsync(Dictionary<int, Producto> catalogo, DateTime fecha, Proveedor mercado, Proveedor distribuidora,
        Proveedor productor, int usuarioId, CancellationToken ct, bool dejarAlgunosBajos = false)
    {
        var aReponer = catalogo.Values
            .Where(p => p.StockActual < Math.Max(p.StockMinimo * 2, 3))
            .Where(p => !dejarAlgunosBajos || _azar.NextDouble() < 0.8)
            .ToList();
        if (aReponer.Count == 0)
            return 0;

        var cantidad = 0;
        foreach (var grupo in aReponer.GroupBy(p => EsFresco(p) ? (p.Nombre.Contains("Zapallo") || p.Nombre.Contains("Boniato") ? productor : mercado) : distribuidora))
        {
            var cuando = fecha.Date.AddHours(7).AddMinutes(_azar.Next(0, 40));
            if (cuando > DateTime.Now)
                cuando = DateTime.Now.AddMinutes(-1);
            var ingreso = new IngresoMercaderia(grupo.Key, grupo.Key == mercado ? OrigenIngreso.CompraMercado : OrigenIngreso.EntregaProveedor,
                cuando, null, 0m, "Dato de demostración", usuarioId);
            foreach (var p in grupo)
            {
                var objetivo = Math.Max(p.StockMinimo * 4, p.Unidad == UnidadMedida.Kg ? 15m : 12m);
                var falta = objetivo - p.StockActual;
                var cant = p.Unidad == UnidadMedida.Kg ? decimal.Round(falta, 3) : Math.Ceiling(falta);
                if (cant <= 0)
                    continue;
                var costo = decimal.Round(p.PrecioVenta * (decimal)(0.55 + _azar.NextDouble() * 0.15), 2);
                ingreso.AgregarLineaDirecta(p, cant, costo);
            }
            if (ingreso.Lineas.Count == 0)
                continue;
            ingreso.MarcarSinFactura();
            foreach (var m in ingreso.Confirmar(catalogo))
                movimientos.Agregar(m);
            ingresos.Agregar(ingreso);
            cantidad++;
        }
        await unidadDeTrabajo.GuardarAsync(ct);
        return cantidad;
    }

    private (Venta Venta, MedioPago Medio, decimal? Entregado) ArmarVenta(Caja caja, int usuarioId, Dictionary<int, Producto> catalogo, DateTime hora)
    {
        var venta = new Venta(caja, usuarioId, null, hora);
        var lista = catalogo.Values.ToList();
        var items = _azar.Next(1, 6);
        foreach (var p in lista.OrderBy(_ => _azar.Next()).Take(items))
        {
            var cantidad = p.Unidad == UnidadMedida.Kg
                ? decimal.Round((decimal)(_azar.NextDouble() * 2.2 + 0.25), 3)
                : _azar.Next(1, 4);
            venta.AgregarLinea(p, cantidad);
        }

        var r = _azar.NextDouble();
        var medio = r < 0.55 ? MedioPago.Efectivo : r < 0.85 ? MedioPago.Debito : MedioPago.Transferencia;
        decimal? entregado = medio == MedioPago.Efectivo ? Math.Ceiling(venta.Total / 100m) * 100m : null;
        return (venta, medio, entregado);
    }

    private static bool EsFresco(Producto p) => p.Categoria?.Nombre is "Frutas" or "Verduras";

    private string Elegir(params string[] opciones) => opciones[_azar.Next(opciones.Length)];
}
