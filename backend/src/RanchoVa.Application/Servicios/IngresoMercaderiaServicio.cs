using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-05 Registrar ingreso de mercadería. Arma el ingreso con sus líneas, lo confirma (stock, costo de
/// referencia y movimientos) y guarda todo junto: si algo falla no queda nada (RNF-07, CP-29).
/// RN-21: el Cajero registra lo que recibe sin precios; el stock entra igual y el Administrador completa
/// después los costos y la factura. El Cajero nunca ve costos.
/// </summary>
public sealed class IngresoMercaderiaServicio(
    IIngresoMercaderiaRepositorio ingresos,
    IProveedorRepositorio proveedores,
    IFacturaProveedorRepositorio facturas,
    IProductoRepositorio productos,
    ITipoEmpaqueRepositorio tiposEmpaque,
    IRangoEmpaqueRepositorio rangos,
    IMovimientoStockRepositorio movimientos,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    public async Task<List<IngresoDto>> ListarAsync(int? proveedorId, DateOnly? desde, DateOnly? hasta, bool verCostos, CancellationToken ct) =>
        (await ingresos.ListarAsync(proveedorId, desde, hasta, ct)).Select(i => ADto(i, verCostos)).ToList();

    public async Task<IngresoDto> ObtenerAsync(int id, bool verCostos, CancellationToken ct) =>
        ADto(await ingresos.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el ingreso {id}."), verCostos);

    public async Task<IngresoDto> RegistrarAsync(CrearIngresoDto datos, int usuarioId, bool esAdministrador, CancellationToken ct)
    {
        if (datos.Lineas is null || datos.Lineas.Count == 0)
            throw new ReglaNegocioException("Agregá al menos un producto al ingreso.");

        var proveedor = await proveedores.ObtenerAsync(datos.ProveedorId, ct)
            ?? throw new ReglaNegocioException("El proveedor elegido no existe.");

        // RN-21: lo que registra el Cajero no lleva precios, tarifa ni factura (los completa el Administrador).
        FacturaProveedor? factura = null;
        if (esAdministrador && datos.FacturaProveedorId is { } facturaId)
            factura = await facturas.ObtenerAsync(facturaId, ct) ?? throw new ReglaNegocioException("La factura elegida no existe.");

        var ingreso = new IngresoMercaderia(proveedor, datos.Origen, datos.Fecha, factura,
            esAdministrador ? datos.TarifaComprador : 0, datos.Observacion, usuarioId, esAdministrador && datos.SinFactura);

        // RN-21: lo que registra el Cajero queda pendiente hasta que el Administrador lo revisa y confirma.
        if (!esAdministrador)
            ingreso.DejarPendienteDeConfirmacion();

        // Cada producto se carga una sola vez, aunque aparezca en varias líneas (CP-65).
        var cargados = new Dictionary<int, Producto>();
        foreach (var dto in datos.Lineas)
        {
            if (!cargados.TryGetValue(dto.ProductoId, out var producto))
            {
                producto = await productos.ObtenerAsync(dto.ProductoId, ct)
                    ?? throw new ReglaNegocioException($"El producto {dto.ProductoId} no existe.");
                cargados[producto.Id] = producto;
            }

            TipoEmpaque? empaque = null;
            RangoEmpaque? rango = null;
            if (dto.TipoEmpaqueId is { } tipoId)
            {
                empaque = await tiposEmpaque.ObtenerAsync(tipoId, ct)
                    ?? throw new ReglaNegocioException("El tipo de empaque elegido no existe.");
                if (!empaque.Activo)
                    throw new ReglaNegocioException($"El empaque «{empaque.Nombre}» está desactivado.");
                rango = await rangos.BuscarAsync(producto.Id, empaque.Id, ct);
            }

            if (empaque is not null)
                ingreso.AgregarLineaPorEmpaque(producto, empaque, rango,
                    dto.CantidadEmpaques ?? 0, dto.PrecioPorEmpaque ?? 0, dto.Cantidad, dto.PesoConfirmado);
            else
                ingreso.AgregarLineaDirecta(producto, dto.Cantidad, dto.CostoUnitario ?? 0);
        }

        // Todas las validaciones ya pasaron: recién ahora se toca el stock.
        var nuevos = ingreso.Confirmar(cargados);

        ingresos.Agregar(ingreso);
        foreach (var movimiento in nuevos)
            movimientos.Agregar(movimiento);

        // Un solo guardado = una sola transacción: ingreso, líneas, stock, costos y movimientos (RNF-07).
        // Si otro usuario cambió el mismo producto al mismo tiempo, el control de concurrencia lo rechaza (409).
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(ingreso, esAdministrador);
    }

    /// <summary>RN-21: el Administrador carga los precios de un ingreso que registró el Cajero.</summary>
    public async Task<IngresoDto> CompletarCostosAsync(int id, CompletarCostosIngresoDto datos, CancellationToken ct)
    {
        var ingreso = await ObtenerParaModificarAsync(id, ct);
        var precios = (datos.Lineas ?? []).ToDictionary(l => l.LineaId, l => l.Precio);
        var productosDelIngreso = ingreso.Lineas.Where(l => l.Producto is not null).Select(l => l.Producto!).DistinctBy(p => p.Id).ToDictionary(p => p.Id);
        var empaques = ingreso.Lineas.Where(l => l.TipoEmpaque is not null).Select(l => l.TipoEmpaque!).DistinctBy(t => t.Id).ToDictionary(t => t.Id);

        ingreso.CompletarCostos(precios, datos.TarifaComprador, empaques, productosDelIngreso);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(ingreso, true);
    }

    /// <summary>CU-22: asocia una factura del proveedor ya cargada (la pantalla la crea antes si es nueva).</summary>
    public async Task<IngresoDto> AsociarFacturaAsync(int id, int facturaId, CancellationToken ct)
    {
        var ingreso = await ObtenerParaModificarAsync(id, ct);
        var factura = await facturas.ObtenerAsync(facturaId, ct) ?? throw new NoEncontradoException($"No existe la factura {facturaId}.");
        ingreso.AsociarFactura(factura);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(ingreso, true);
    }

    public async Task<IngresoDto> MarcarSinFacturaAsync(int id, CancellationToken ct)
    {
        var ingreso = await ObtenerParaModificarAsync(id, ct);
        ingreso.MarcarSinFactura();
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(ingreso, true);
    }

    private async Task<IngresoMercaderia> ObtenerParaModificarAsync(int id, CancellationToken ct) =>
        await ingresos.ObtenerParaModificarAsync(id, ct) ?? throw new NoEncontradoException($"No existe el ingreso {id}.");

    /// <summary>Al Cajero se le devuelve el ingreso sin costos (RN-21).</summary>
    private static IngresoDto ADto(IngresoMercaderia i, bool verCostos) => new(
        i.Id,
        i.Fecha,
        i.ProveedorId,
        i.Proveedor?.Nombre ?? string.Empty,
        i.Origen,
        i.FacturaProveedorId,
        i.FacturaProveedor?.Numero,
        verCostos ? i.TarifaComprador : 0,
        i.Observacion,
        verCostos ? i.TotalMercaderia : 0,
        verCostos ? i.TotalLogistica : 0,
        verCostos ? i.Total : 0,
        i.Lineas.Select(l => new LineaIngresoDetalleDto(
            l.ProductoId,
            l.Producto?.Nombre ?? string.Empty,
            l.Producto?.Unidad ?? UnidadMedida.Unidad,
            l.TipoEmpaque?.Nombre,
            l.CantidadEmpaques,
            verCostos ? l.PrecioPorEmpaque : null,
            l.Cantidad,
            verCostos ? l.CostoMercaderia : 0,
            verCostos ? l.CostoFlete : 0,
            verCostos ? l.CostoComprador : 0,
            verCostos ? l.CostoUnitario : 0,
            l.FueraDeRango,
            l.Id)).ToList(),
        i.Estado,
        i.FacturaPendiente,
        i.SinFactura,
        verCostos);
}
