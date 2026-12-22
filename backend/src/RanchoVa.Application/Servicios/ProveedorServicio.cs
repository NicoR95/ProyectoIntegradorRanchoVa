using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>CU-04 Gestionar proveedores: alta, modificación y desactivación (RF-03).</summary>
public sealed class ProveedorServicio(IProveedorRepositorio proveedores, IUnidadDeTrabajo unidadDeTrabajo)
{
    public async Task<List<ProveedorDto>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct)
    {
        var lista = await proveedores.ListarAsync(texto, incluirInactivos, ct);
        return lista.Select(ADto).ToList();
    }

    public async Task<ProveedorDto> ObtenerAsync(int id, CancellationToken ct) => ADto(await ObtenerEntidadAsync(id, ct));

    /// <summary>
    /// CP-26: proveedor con RUT válido. CP-27: RUT inválido o repetido, no se registra.
    /// CP-79: productor familiar con cédula válida. CP-80: cédula inválida o repetida, no se registra.
    /// </summary>
    public async Task<ProveedorDto> CrearAsync(GuardarProveedorDto datos, CancellationToken ct)
    {
        var proveedor = new Proveedor(datos.Nombre, datos.Documento, datos.Telefono, datos.TipoDocumento); // valida el documento
        await ExigirDocumentoLibreAsync(proveedor.Documento, null, ct);

        proveedores.Agregar(proveedor);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(proveedor);
    }

    public async Task<ProveedorDto> ActualizarAsync(int id, GuardarProveedorDto datos, CancellationToken ct)
    {
        var proveedor = await ObtenerEntidadAsync(id, ct);

        var documento = Proveedor.NormalizarDocumento(datos.TipoDocumento, datos.Documento);
        if (documento != proveedor.Documento || datos.TipoDocumento != proveedor.TipoDocumento)
        {
            await ExigirDocumentoLibreAsync(documento, id, ct);
            proveedor.CambiarDocumento(datos.TipoDocumento, documento);
        }

        proveedor.ActualizarDatos(datos.Nombre, datos.Telefono);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(proveedor);
    }

    /// <summary>Un proveedor desactivado no se ofrece en los ingresos nuevos, pero conserva los anteriores.</summary>
    public async Task<ProveedorDto> CambiarEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var proveedor = await ObtenerEntidadAsync(id, ct);
        if (activo) proveedor.Activar(); else proveedor.Desactivar();

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(proveedor);
    }

    private async Task ExigirDocumentoLibreAsync(string documento, int? excluirId, CancellationToken ct)
    {
        if (await proveedores.ExisteDocumentoAsync(documento, excluirId, ct))
            throw new ConflictoException($"Ya existe un proveedor con el documento {documento}."); // CP-27, CP-80
    }

    private async Task<Proveedor> ObtenerEntidadAsync(int id, CancellationToken ct)
        => await proveedores.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el proveedor {id}.");

    private static ProveedorDto ADto(Proveedor p) => new(p.Id, p.Nombre, p.TipoDocumento, p.Documento, p.Telefono, p.Activo);
}
