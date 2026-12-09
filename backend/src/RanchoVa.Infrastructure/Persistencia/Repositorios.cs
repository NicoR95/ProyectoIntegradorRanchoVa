using Microsoft.EntityFrameworkCore;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Infrastructure.Persistencia;

internal sealed class CategoriaRepositorio(RanchoVaDbContext db) : ICategoriaRepositorio
{
    public Task<List<Categoria>> ListarAsync(bool incluirInactivas, CancellationToken ct) =>
        db.Categorias
            .Where(c => incluirInactivas || c.Activa)
            .OrderBy(c => c.Id)
            .ToListAsync(ct);

    public Task<Categoria?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Categorias.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct) =>
        db.Categorias.AnyAsync(c => c.Nombre == nombre && c.Id != excluirId, ct);

    public void Agregar(Categoria categoria) => db.Categorias.Add(categoria);
}

internal sealed class ProductoRepositorio(RanchoVaDbContext db) : IProductoRepositorio
{
    public Task<List<Producto>> BuscarAsync(string? texto, int? categoriaId, bool incluirInactivos, CancellationToken ct)
    {
        var consulta = db.Productos.Include(p => p.Categoria).AsQueryable();

        if (!incluirInactivos)
            consulta = consulta.Where(p => p.Activo); // RN-12: los inactivos no aparecen en venta ni merma

        if (categoriaId is not null)
            consulta = consulta.Where(p => p.CategoriaId == categoriaId);

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            consulta = consulta.Where(p => p.Nombre.Contains(t) || p.Codigo.Contains(t));
        }

        return consulta.OrderBy(p => p.Nombre).ToListAsync(ct);
    }

    public Task<Producto?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Productos.Include(p => p.Categoria).FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct) =>
        db.Productos.AnyAsync(p => p.Codigo == codigo && p.Id != excluirId, ct);

    public Task<Producto?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct) =>
        db.Productos.Include(p => p.Categoria).FirstOrDefaultAsync(p => p.Codigo == codigo, ct);

    public void Agregar(Producto producto) => db.Productos.Add(producto);
}

internal sealed class UsuarioRepositorio(RanchoVaDbContext db) : IUsuarioRepositorio
{
    // Con seguimiento de cambios: al iniciar sesión se actualiza el último ingreso o la contraseña.
    public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken ct) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario, ct);

    public Task<Usuario?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<bool> EstaActivoAsync(int id, CancellationToken ct) =>
        db.Usuarios.AnyAsync(u => u.Id == id && u.Activo, ct);

    public Task<bool> HayUsuariosAsync(CancellationToken ct) => db.Usuarios.AnyAsync(ct);

    public Task<List<Usuario>> ListarAsync(CancellationToken ct) =>
        db.Usuarios.AsNoTracking()
            .OrderByDescending(u => u.Activo)
            .ThenBy(u => u.NombreCompleto)
            .ToListAsync(ct);

    public Task<Usuario?> ObtenerParaModificarAsync(int id, CancellationToken ct) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<int> ContarAdministradoresActivosAsync(CancellationToken ct) =>
        db.Usuarios.CountAsync(u => u.Rol == Rol.Administrador && u.Activo, ct);

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);
}

internal sealed class ProveedorRepositorio(RanchoVaDbContext db) : IProveedorRepositorio
{
    public Task<List<Proveedor>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct)
    {
        var consulta = db.Proveedores.AsQueryable();

        if (!incluirInactivos)
            consulta = consulta.Where(p => p.Activo);

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            consulta = consulta.Where(p => p.Nombre.Contains(t) || p.Rut.Contains(t));
        }

        return consulta.OrderBy(p => p.Nombre).ToListAsync(ct);
    }

    public Task<Proveedor?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Proveedores.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExisteRutAsync(string rut, int? excluirId, CancellationToken ct) =>
        db.Proveedores.AnyAsync(p => p.Rut == rut && p.Id != excluirId, ct);

    public void Agregar(Proveedor proveedor) => db.Proveedores.Add(proveedor);
}

internal sealed class FacturaProveedorRepositorio(RanchoVaDbContext db) : IFacturaProveedorRepositorio
{
    public Task<List<FacturaProveedor>> ListarAsync(int? proveedorId, DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var consulta = db.FacturasProveedor.AsNoTracking()
            .Include(f => f.Proveedor)
            .Include(f => f.Pagos)
            .AsQueryable();

        if (proveedorId is not null)
            consulta = consulta.Where(f => f.ProveedorId == proveedorId);
        if (desde is not null)
        {
            var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(f => f.Fecha >= inicio);
        }
        if (hasta is not null)
        {
            var fin = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); // incluye todo el día «hasta»
            consulta = consulta.Where(f => f.Fecha < fin);
        }

        return consulta.OrderByDescending(f => f.Fecha).ToListAsync(ct);
    }

    public Task<FacturaProveedor?> ObtenerAsync(int id, CancellationToken ct) =>
        db.FacturasProveedor
            .Include(f => f.Proveedor)
            .Include(f => f.Pagos)
            .FirstOrDefaultAsync(f => f.Id == id, ct);

    public Task<bool> ExisteNumeroAsync(int proveedorId, string numero, CancellationToken ct) =>
        db.FacturasProveedor.AnyAsync(f => f.ProveedorId == proveedorId && f.Numero == numero, ct);

    public void Agregar(FacturaProveedor factura) => db.FacturasProveedor.Add(factura);
}
