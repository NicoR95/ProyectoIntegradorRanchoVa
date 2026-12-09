using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RanchoVa.Application.Comun;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Infrastructure.Persistencia;

public class RanchoVaDbContext(DbContextOptions<RanchoVaDbContext> options) : DbContext(options), IUnidadDeTrabajo
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<FacturaProveedor> FacturasProveedor => Set<FacturaProveedor>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RanchoVaDbContext).Assembly);
    }

    public async Task GuardarAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoException("Otro usuario modificó este registro al mismo tiempo. Volvé a cargar los datos e intentá de nuevo.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // 2601 / 2627: violación de índice único (código de producto, nombre de categoría, usuario, RUT o número de factura repetido).
            throw new ConflictoException("Ya existe un registro con ese código o nombre.");
        }
    }
}
