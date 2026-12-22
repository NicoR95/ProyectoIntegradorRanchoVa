using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>CU-26 Gestionar descuentos: promociones por día, cupones y convenios con empresas (solo Administrador).</summary>
public sealed class DescuentoServicio(
    IDescuentoRepositorio descuentos,
    ICategoriaRepositorio categorias,
    IProductoRepositorio productos,
    IClienteRepositorio clientes,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    public async Task<List<DescuentoDto>> ListarAsync(TipoDescuento? tipo, CancellationToken ct)
    {
        var lista = await descuentos.ListarAsync(tipo, ct);
        var nombres = await NombresAsync(lista, ct);
        return lista.Select(d => ADto(d, nombres)).ToList();
    }

    public async Task<DescuentoDto> CrearAsync(GuardarDescuentoDto datos, CancellationToken ct)
    {
        await ValidarReferenciasAsync(datos, ct);
        var descuento = new Descuento(datos.Tipo, datos.Nombre, datos.Porcentaje, datos.CategoriaId, datos.ProductoId, (DiasSemana)datos.Dias,
            datos.VigenteDesde, datos.VigenteHasta, datos.Codigo, datos.ClienteId, datos.UsosMaximos, datos.SoloClientes);
        if (descuento.Codigo is not null && await descuentos.ExisteCodigoAsync(descuento.Codigo, null, ct))
            throw new ConflictoException($"Ya existe un cupón con el código {descuento.Codigo}."); // CP-88

        descuentos.Agregar(descuento);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(descuento, await NombresAsync([descuento], ct));
    }

    public async Task<DescuentoDto> ActualizarAsync(int id, GuardarDescuentoDto datos, CancellationToken ct)
    {
        var descuento = await ObtenerEntidadAsync(id, ct);
        await ValidarReferenciasAsync(datos, ct);
        descuento.Actualizar(datos.Nombre, datos.Porcentaje, datos.CategoriaId, datos.ProductoId, (DiasSemana)datos.Dias,
            datos.VigenteDesde, datos.VigenteHasta, datos.Codigo, datos.ClienteId, datos.UsosMaximos, datos.SoloClientes);
        if (descuento.Codigo is not null && await descuentos.ExisteCodigoAsync(descuento.Codigo, id, ct))
            throw new ConflictoException($"Ya existe un cupón con el código {descuento.Codigo}.");

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(descuento, await NombresAsync([descuento], ct));
    }

    public async Task<DescuentoDto> CambiarEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var descuento = await ObtenerEntidadAsync(id, ct);
        descuento.CambiarEstado(activo);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(descuento, await NombresAsync([descuento], ct));
    }

    private async Task<Descuento> ObtenerEntidadAsync(int id, CancellationToken ct) =>
        await descuentos.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el descuento {id}.");

    private async Task ValidarReferenciasAsync(GuardarDescuentoDto datos, CancellationToken ct)
    {
        if (datos.ProductoId is { } p && await productos.ObtenerAsync(p, ct) is null)
            throw new ReglaNegocioException("El producto elegido no existe.");
        if (datos.ProductoId is null && datos.CategoriaId is { } c && await categorias.ObtenerAsync(c, ct) is null)
            throw new ReglaNegocioException("La categoría elegida no existe.");
        if (datos.Tipo == TipoDescuento.Cupon && datos.ClienteId is { } cl && await clientes.ObtenerAsync(cl, ct) is null)
            throw new ReglaNegocioException("El cliente elegido no existe.");
    }

    private sealed record Nombres(Dictionary<int, string> Categorias, Dictionary<int, string> Productos, Dictionary<int, string> Clientes);

    private async Task<Nombres> NombresAsync(IEnumerable<Descuento> lista, CancellationToken ct)
    {
        var cats = (await categorias.ListarAsync(true, ct)).ToDictionary(c => c.Id, c => c.Nombre);
        var prods = new Dictionary<int, string>();
        var clis = new Dictionary<int, string>();
        foreach (var d in lista)
        {
            if (d.ProductoId is { } p && !prods.ContainsKey(p))
                prods[p] = (await productos.ObtenerAsync(p, ct))?.Nombre ?? "—";
            if (d.ClienteId is { } c && !clis.ContainsKey(c))
                clis[c] = (await clientes.ObtenerAsync(c, ct))?.NombreCompleto ?? "—";
        }
        return new Nombres(cats, prods, clis);
    }

    private static DescuentoDto ADto(Descuento d, Nombres n) => new(
        d.Id, d.Tipo, d.Nombre, d.Porcentaje,
        d.CategoriaId, d.CategoriaId is { } c ? n.Categorias.GetValueOrDefault(c) : null,
        d.ProductoId, d.ProductoId is { } p ? n.Productos.GetValueOrDefault(p) : null,
        (int)d.Dias, d.VigenteDesde, d.VigenteHasta, d.Codigo,
        d.ClienteId, d.ClienteId is { } cl ? n.Clientes.GetValueOrDefault(cl) : null,
        d.UsosMaximos, d.Usos, d.SoloClientes, d.Activo, d.RigeEn(DateTime.Now));
}
