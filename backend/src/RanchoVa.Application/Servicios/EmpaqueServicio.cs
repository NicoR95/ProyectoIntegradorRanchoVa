using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>CU-24 Gestionar empaques y rangos de peso (solo Administrador). Alimenta el cálculo de CU-05.</summary>
public sealed class EmpaqueServicio(
    ITipoEmpaqueRepositorio tipos,
    IRangoEmpaqueRepositorio rangos,
    IProductoRepositorio productos,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    // ---------- Tipos de empaque ----------

    public async Task<List<TipoEmpaqueDto>> ListarTiposAsync(bool incluirInactivos, CancellationToken ct) =>
        (await tipos.ListarAsync(incluirInactivos, ct)).Select(ADto).ToList();

    public async Task<TipoEmpaqueDto> CrearTipoAsync(GuardarTipoEmpaqueDto datos, CancellationToken ct)
    {
        var tipo = new TipoEmpaque(datos.Nombre, datos.TarifaFlete, datos.CuentaComoBulto);
        await ExigirNombreLibreAsync(tipo.Nombre, null, ct);

        tipos.Agregar(tipo);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(tipo);
    }

    public async Task<TipoEmpaqueDto> ActualizarTipoAsync(int id, GuardarTipoEmpaqueDto datos, CancellationToken ct)
    {
        var tipo = await ObtenerTipoAsync(id, ct);
        await ExigirNombreLibreAsync(datos.Nombre.Trim(), id, ct);

        tipo.Actualizar(datos.Nombre, datos.TarifaFlete, datos.CuentaComoBulto); // los ingresos anteriores no cambian (CP-68)
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(tipo);
    }

    public async Task<TipoEmpaqueDto> CambiarEstadoTipoAsync(int id, bool activo, CancellationToken ct)
    {
        var tipo = await ObtenerTipoAsync(id, ct);
        if (activo) tipo.Activar(); else tipo.Desactivar();
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(tipo);
    }

    // ---------- Rangos de peso (RN-15) ----------

    public async Task<List<RangoEmpaqueDto>> ListarRangosAsync(int? productoId, CancellationToken ct) =>
        (await rangos.ListarAsync(productoId, ct)).Select(ADto).ToList();

    /// <summary>Crea el rango o, si ya existe para ese producto y empaque, le cambia los pesos.</summary>
    public async Task<RangoEmpaqueDto> GuardarRangoAsync(GuardarRangoEmpaqueDto datos, CancellationToken ct)
    {
        var producto = await productos.ObtenerAsync(datos.ProductoId, ct)
            ?? throw new ReglaNegocioException("El producto elegido no existe.");
        var tipo = await ObtenerTipoAsync(datos.TipoEmpaqueId, ct);

        var rango = await rangos.BuscarAsync(producto.Id, tipo.Id, ct);
        if (rango is null)
        {
            rango = new RangoEmpaque(producto, tipo.Id, datos.PesoMinimo, datos.PesoMaximo); // CP-67
            rangos.Agregar(rango);
        }
        else
        {
            rango.CambiarPesos(datos.PesoMinimo, datos.PesoMaximo);
        }

        await unidadDeTrabajo.GuardarAsync(ct);
        return new RangoEmpaqueDto(rango.Id, producto.Id, producto.Nombre, tipo.Id, tipo.Nombre,
            rango.PesoMinimo, rango.PesoMaximo, rango.PesoPromedio);
    }

    public async Task EliminarRangoAsync(int id, CancellationToken ct)
    {
        var rango = await rangos.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el rango {id}.");
        rangos.Eliminar(rango);
        await unidadDeTrabajo.GuardarAsync(ct);
    }

    private async Task ExigirNombreLibreAsync(string nombre, int? excluirId, CancellationToken ct)
    {
        if (await tipos.ExisteNombreAsync(nombre, excluirId, ct))
            throw new ConflictoException($"Ya existe el empaque «{nombre}».");
    }

    private async Task<TipoEmpaque> ObtenerTipoAsync(int id, CancellationToken ct) =>
        await tipos.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el tipo de empaque {id}.");

    private static TipoEmpaqueDto ADto(TipoEmpaque t) => new(t.Id, t.Nombre, t.TarifaFlete, t.CuentaComoBulto, t.Activo);

    private static RangoEmpaqueDto ADto(RangoEmpaque r) => new(r.Id, r.ProductoId, r.Producto?.Nombre ?? string.Empty,
        r.TipoEmpaqueId, r.TipoEmpaque?.Nombre ?? string.Empty, r.PesoMinimo, r.PesoMaximo, r.PesoPromedio);
}
