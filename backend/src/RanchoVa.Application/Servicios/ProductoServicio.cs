using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>CU-03: gestión de productos.</summary>
public sealed class ProductoServicio(
    IProductoRepositorio productos,
    ICategoriaRepositorio categorias,
    IUnidadDeTrabajo unidadDeTrabajo,
    IAvisoRepositorio? avisos = null) // RF-16: si está disponible, avisa al mostrador los cambios de precio
{
    public async Task<List<ProductoDto>> BuscarAsync(string? texto, int? categoriaId, bool incluirInactivos, CancellationToken ct)
    {
        var lista = await productos.BuscarAsync(texto, categoriaId, incluirInactivos, ct);
        return lista.Select(p => ADto(p)).ToList();
    }

    public async Task<ProductoDto> ObtenerAsync(int id, CancellationToken ct)
        => ADto(await ObtenerEntidadAsync(id, ct));

    /// <summary>
    /// Búsqueda por código de barras (lector) o código interno. Solo devuelve productos activos,
    /// porque la usa la venta: un producto inactivo no se puede vender (RN-12). CP-49 y CP-50.
    /// </summary>
    public async Task<ProductoDto> ObtenerPorCodigoAsync(string codigo, CancellationToken ct)
    {
        var producto = await productos.ObtenerPorCodigoAsync(Producto.NormalizarCodigo(codigo), ct);
        if (producto is null || !producto.Activo)
            throw new NoEncontradoException($"No hay ningún producto activo con el código {codigo.Trim()}.");

        return ADto(producto);
    }

    public async Task<ProductoDto> CrearAsync(CrearProductoDto datos, CancellationToken ct)
    {
        var categoria = await ObtenerCategoriaActivaAsync(datos.CategoriaId, ct);

        var codigo = Producto.NormalizarCodigo(datos.Codigo);
        if (await productos.ExisteCodigoAsync(codigo, null, ct))
            throw new ConflictoException($"Ya existe un producto con el código {codigo}."); // CP-24

        var producto = new Producto(codigo, datos.Nombre, datos.CategoriaId, datos.Unidad, datos.PrecioVenta, datos.StockMinimo);
        producto.DefinirPesoPromedioPieza(datos.PesoPromedioPieza); // RN-16

        productos.Agregar(producto);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(producto, categoria.Nombre);
    }

    public async Task<ProductoDto> ActualizarAsync(int id, ActualizarProductoDto datos, CancellationToken ct, int? usuarioId = null)
    {
        var producto = await ObtenerEntidadAsync(id, ct);
        var categoria = await ObtenerCategoriaActivaAsync(datos.CategoriaId, ct);
        var precioAnterior = producto.PrecioVenta;

        producto.ActualizarDatos(datos.Nombre, datos.CategoriaId, datos.PrecioVenta, datos.StockMinimo);
        producto.DefinirPesoPromedioPieza(datos.PesoPromedioPieza); // RN-16

        // RF-16: el cambio de precio llega como aviso al mostrador, en la misma transacción.
        if (avisos is not null && producto.PrecioVenta != precioAnterior && producto.Activo)
            avisos.Agregar(Aviso.CambioDePrecio(producto, precioAnterior, usuarioId, DateTime.Now));

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(producto, categoria.Nombre);
    }

    public async Task<ProductoDto> CambiarEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var producto = await ObtenerEntidadAsync(id, ct);
        if (activo) producto.Activar(); else producto.Desactivar(); // CP-25

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(producto);
    }

    private async Task<Producto> ObtenerEntidadAsync(int id, CancellationToken ct)
        => await productos.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el producto {id}.");

    private async Task<Categoria> ObtenerCategoriaActivaAsync(int categoriaId, CancellationToken ct)
    {
        var categoria = await categorias.ObtenerAsync(categoriaId, ct)
            ?? throw new ReglaNegocioException("La categoría seleccionada no existe.");

        if (!categoria.Activa)
            throw new ReglaNegocioException($"La categoría «{categoria.Nombre}» está desactivada.");

        return categoria;
    }

    private static ProductoDto ADto(Producto p, string? nombreCategoria = null) => new(
        p.Id,
        p.Codigo,
        p.Nombre,
        p.CategoriaId,
        nombreCategoria ?? p.Categoria?.Nombre ?? string.Empty,
        p.Unidad,
        p.PrecioVenta,
        p.CostoReferencia,
        p.CalcularMargen(),
        p.StockActual,
        p.StockMinimo,
        p.EstaBajoMinimo(),
        p.Activo,
        p.PesoPromedioPieza);
}
