using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-06 Registrar merma, CU-18 Registrar ajuste de inventario y CU-19 Consultar movimientos de stock.
/// Cada cambio de stock deja un movimiento trazable con fecha, usuario y motivo (RF-05, RN-09).
/// </summary>
public sealed class StockServicio(
    IProductoRepositorio productos,
    IMovimientoStockRepositorio movimientos,
    IUsuarioRepositorio usuarios,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    public const int MaximoMovimientos = 500;

    /// <summary>
    /// CU-06: registra las mermas de un turno de reposición (RNF-08). Se guardan todas juntas o ninguna:
    /// si una línea no es válida, no se descuenta nada (CP-31 a CP-33).
    /// </summary>
    public async Task<List<MovimientoDto>> RegistrarMermasAsync(RegistrarMermasDto datos, int usuarioId, CancellationToken ct)
    {
        if (datos.Lineas is null || datos.Lineas.Count == 0)
            throw new ReglaNegocioException("Agregá al menos un producto a la merma.");

        var fecha = DateTime.Now;
        var cargados = new Dictionary<int, Producto>();
        var nuevos = new List<MovimientoStock>();

        foreach (var linea in datos.Lineas)
        {
            if (!cargados.TryGetValue(linea.ProductoId, out var producto))
            {
                producto = await productos.ObtenerAsync(linea.ProductoId, ct)
                    ?? throw new ReglaNegocioException($"El producto {linea.ProductoId} no existe.");
                cargados[producto.Id] = producto;
            }

            try
            {
                nuevos.Add(producto.RegistrarMerma(linea.Cantidad, linea.Piezas, datos.Turno, linea.Motivo, linea.Comentario, usuarioId, fecha));
            }
            catch (ReglaNegocioException ex)
            {
                // Se aclara de qué producto es el error, porque una merma de turno tiene varias líneas.
                throw new ReglaNegocioException($"{producto.Nombre}: {ex.Message}");
            }
        }

        foreach (var movimiento in nuevos)
            movimientos.Agregar(movimiento);

        // Un solo guardado: todas las líneas o ninguna. Si otro usuario cambió el mismo producto, responde 409.
        await unidadDeTrabajo.GuardarAsync(ct);

        var nombre = await NombreUsuarioAsync(usuarioId, ct);
        return nuevos.Select(m => ADto(m, nombre)).ToList();
    }

    /// <summary>CU-18: solo el Administrador (la política se aplica en el controlador, CP-35).</summary>
    public async Task<ResultadoAjusteDto> AjustarAsync(AjusteStockDto datos, int usuarioId, CancellationToken ct)
    {
        var producto = await productos.ObtenerAsync(datos.ProductoId, ct)
            ?? throw new NoEncontradoException($"No existe el producto {datos.ProductoId}.");

        var anterior = producto.StockActual;
        var movimiento = producto.AjustarStock(datos.StockContado, datos.Motivo, usuarioId, DateTime.Now);
        if (movimiento is null)
            return new ResultadoAjusteDto(false, anterior, anterior, 0, null); // CP-36: sin movimiento

        movimientos.Agregar(movimiento);
        await unidadDeTrabajo.GuardarAsync(ct);

        return new ResultadoAjusteDto(true, anterior, producto.StockActual, movimiento.Cantidad,
            ADto(movimiento, await NombreUsuarioAsync(usuarioId, ct)));
    }

    /// <summary>CU-19: historial por producto, período y tipo (CP-37, CP-38).</summary>
    public async Task<List<MovimientoDto>> ListarAsync(int? productoId, DateOnly? desde, DateOnly? hasta, TipoMovimiento? tipo, CancellationToken ct)
    {
        if (desde is not null && hasta is not null && desde > hasta)
            throw new ReglaNegocioException("La fecha «desde» no puede ser posterior a «hasta».");

        var lista = await movimientos.ListarAsync(productoId, desde, hasta, tipo, MaximoMovimientos, ct);
        var nombres = (await usuarios.ListarAsync(ct)).ToDictionary(u => u.Id, u => u.NombreCompleto);
        return lista.Select(m => ADto(m, nombres.GetValueOrDefault(m.UsuarioId, "—"))).ToList();
    }

    private async Task<string> NombreUsuarioAsync(int id, CancellationToken ct) =>
        (await usuarios.ObtenerAsync(id, ct))?.NombreCompleto ?? "—";

    private static MovimientoDto ADto(MovimientoStock m, string usuario) => new(
        m.Id,
        m.Fecha,
        m.Tipo,
        m.ProductoId,
        m.Producto?.Codigo ?? string.Empty,
        m.Producto?.Nombre ?? string.Empty,
        m.Producto?.Unidad ?? UnidadMedida.Unidad,
        m.Cantidad,
        m.StockResultante,
        usuario,
        m.Detalle,
        m.Turno,
        m.Motivo,
        m.Piezas,
        m.VentaId,
        m.IngresoMercaderiaId);

    /// <summary>
    /// CU-12 Consultar alertas de stock mínimo (RF-09): productos activos por debajo del mínimo, visibles para
    /// ambos roles. Se calcula en cada consulta, así refleja siempre el último movimiento.
    /// </summary>
    public async Task<List<AlertaStockDto>> AlertasAsync(CancellationToken ct) =>
        ArmarAlertas(await productos.BuscarAsync(null, null, false, ct));

    /// <summary>Cálculo puro de las alertas: negativos, después en cero, después los más vacíos respecto del mínimo.</summary>
    public static List<AlertaStockDto> ArmarAlertas(IEnumerable<Producto> lista) =>
        lista
            .Where(p => p.StockActual < p.StockMinimo)
            .Select(p => new AlertaStockDto(
                p.Id, p.Codigo, p.Nombre, p.Categoria?.Nombre ?? string.Empty, p.Unidad,
                p.StockActual, p.StockMinimo,
                Faltante: p.StockMinimo - p.StockActual,
                Nivel: p.StockActual < 0 ? "Negativo" : p.StockActual == 0 ? "SinStock" : "Bajo"))
            .OrderBy(a => a.Nivel switch { "Negativo" => 0, "SinStock" => 1, _ => 2 })
            .ThenBy(a => a.StockMinimo == 0 ? 1m : a.StockActual / a.StockMinimo) // los más vacíos primero
            .ThenBy(a => a.Nombre)
            .ToList();
}
