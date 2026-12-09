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

    /// <summary>Búsqueda exacta por código, ya normalizado: es la que usa el lector de código de barras (CP-49).</summary>
    Task<Producto?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct);

    void Agregar(Producto producto);
}

public interface IUsuarioRepositorio
{
    /// <summary>Busca por nombre de usuario ya normalizado (ver <see cref="Usuario.NormalizarNombreUsuario"/>).</summary>
    Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken ct);
    Task<Usuario?> ObtenerAsync(int id, CancellationToken ct);

    /// <summary>Consulta liviana que la API hace en cada llamada para rechazar a usuarios desactivados (RN-11).</summary>
    Task<bool> EstaActivoAsync(int id, CancellationToken ct);

    Task<bool> HayUsuariosAsync(CancellationToken ct);

    /// <summary>Todos los usuarios, activos e inactivos, para la pantalla Usuarios (CU-02).</summary>
    Task<List<Usuario>> ListarAsync(CancellationToken ct);

    /// <summary>Igual que <see cref="ObtenerAsync"/> pero con seguimiento de cambios, para modificar el usuario.</summary>
    Task<Usuario?> ObtenerParaModificarAsync(int id, CancellationToken ct);

    /// <summary>Cantidad de Administradores activos, para controlar RN-11.</summary>
    Task<int> ContarAdministradoresActivosAsync(CancellationToken ct);

    void Agregar(Usuario usuario);
}

public interface IProveedorRepositorio
{
    Task<List<Proveedor>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct);
    Task<Proveedor?> ObtenerAsync(int id, CancellationToken ct);
    Task<bool> ExisteRutAsync(string rut, int? excluirId, CancellationToken ct);
    void Agregar(Proveedor proveedor);
}

public interface IFacturaProveedorRepositorio
{
    /// <summary>Facturas con su proveedor y sus pagos, filtradas por proveedor y por fecha de la factura.</summary>
    Task<List<FacturaProveedor>> ListarAsync(int? proveedorId, DateOnly? desde, DateOnly? hasta, CancellationToken ct);

    /// <summary>Con seguimiento de cambios y con los pagos cargados, para registrar un pago o adjuntar el archivo.</summary>
    Task<FacturaProveedor?> ObtenerAsync(int id, CancellationToken ct);

    Task<bool> ExisteNumeroAsync(int proveedorId, string numero, CancellationToken ct);
    void Agregar(FacturaProveedor factura);
}

public interface IUnidadDeTrabajo
{
    /// <summary>Guarda todos los cambios en una única transacción.</summary>
    Task GuardarAsync(CancellationToken ct);
}
