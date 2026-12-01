using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Persistencia;

// Interfaces que la capa de infraestructura implementa con Entity Framework Core.
// Así los servicios no dependen de la base de datos y se pueden probar con implementaciones falsas.

public interface ICategoriaRepositorio
{
    Task<List<Categoria>> ListarAsync(bool incluirInactivas, CancellationToken ct);
    Task<Categoria?> ObtenerAsync(int id, CancellationToken ct);
    Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct);
    void Agregar(Categoria categoria);
}

public interface IProductoRepositorio
{
    Task<List<Producto>> BuscarAsync(string? texto, int? categoriaId, bool incluirInactivos, CancellationToken ct);
    Task<Producto?> ObtenerAsync(int id, CancellationToken ct);
    Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct);
    void Agregar(Producto producto);
}

public interface IUsuarioRepositorio
{
    Task<Usuario?> ObtenerPorCognitoSubAsync(string cognitoSub, CancellationToken ct);
}

public interface IUnidadDeTrabajo
{
    /// <summary>Guarda todos los cambios en una única transacción.</summary>
    Task GuardarAsync(CancellationToken ct);
}
