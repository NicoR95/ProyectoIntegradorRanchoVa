using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>CU-03: gestión de categorías.</summary>
public sealed class CategoriaServicio(ICategoriaRepositorio categorias, IUnidadDeTrabajo unidadDeTrabajo)
{
    public async Task<List<CategoriaDto>> ListarAsync(bool incluirInactivas, CancellationToken ct)
    {
        var lista = await categorias.ListarAsync(incluirInactivas, ct);
        return lista.Select(ADto).ToList();
    }

    public async Task<CategoriaDto> CrearAsync(GuardarCategoriaDto datos, CancellationToken ct)
    {
        var categoria = new Categoria(datos.Nombre);
        await ValidarNombreUnicoAsync(categoria.Nombre, null, ct);

        categorias.Agregar(categoria);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(categoria);
    }

    public async Task<CategoriaDto> RenombrarAsync(int id, GuardarCategoriaDto datos, CancellationToken ct)
    {
        var categoria = await categorias.ObtenerAsync(id, ct)
            ?? throw new NoEncontradoException($"No existe la categoría {id}.");

        categoria.CambiarNombre(datos.Nombre);
        await ValidarNombreUnicoAsync(categoria.Nombre, id, ct);

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(categoria);
    }

    private async Task ValidarNombreUnicoAsync(string nombre, int? excluirId, CancellationToken ct)
    {
        if (await categorias.ExisteNombreAsync(nombre, excluirId, ct))
            throw new ConflictoException($"Ya existe la categoría «{nombre}».");
    }

    private static CategoriaDto ADto(Categoria c) => new(c.Id, c.Nombre, c.Activa);
}
