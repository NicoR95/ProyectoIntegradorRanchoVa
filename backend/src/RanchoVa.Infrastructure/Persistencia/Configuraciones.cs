using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Infrastructure.Persistencia;

internal sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("Usuarios");
        b.HasKey(u => u.Id);
        b.Property(u => u.NombreUsuario).HasMaxLength(Usuario.LargoMaximoNombreUsuario).IsRequired();
        b.Property(u => u.NombreCompleto).HasMaxLength(Usuario.LargoMaximoNombreCompleto).IsRequired();
        b.Property(u => u.ContrasenaHash).HasMaxLength(200).IsRequired(); // solo el hash, nunca la contraseña
        b.Property(u => u.Rol).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(u => u.NombreUsuario).IsUnique();
    }
}

internal sealed class CategoriaConfiguracion : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> b)
    {
        b.ToTable("Categorias");
        b.HasKey(c => c.Id);
        b.Property(c => c.Nombre).HasMaxLength(Categoria.LargoMaximoNombre).IsRequired();
        b.HasIndex(c => c.Nombre).IsUnique();

        // Las seis categorías definidas en el Sprint 2.
        b.HasData(
            new { Id = 1, Nombre = "Frutas", Activa = true },
            new { Id = 2, Nombre = "Verduras", Activa = true },
            new { Id = 3, Nombre = "Almacén", Activa = true },
            new { Id = 4, Nombre = "Bebidas", Activa = true },
            new { Id = 5, Nombre = "Mascotas", Activa = true },
            new { Id = 6, Nombre = "Naturales", Activa = true });
    }
}

internal sealed class ProductoConfiguracion : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> b)
    {
        b.ToTable("Productos");
        b.HasKey(p => p.Id);
        b.Property(p => p.Codigo).HasMaxLength(Producto.LargoMaximoCodigo).IsRequired();
        b.Property(p => p.Nombre).HasMaxLength(Producto.LargoMaximoNombre).IsRequired();
        b.Property(p => p.Unidad).HasConversion<string>().HasMaxLength(10);
        b.Property(p => p.PrecioVenta).HasPrecision(12, 2);
        b.Property(p => p.CostoReferencia).HasPrecision(12, 2);
        b.Property(p => p.StockActual).HasPrecision(12, 3);
        b.Property(p => p.StockMinimo).HasPrecision(12, 3);
        b.Property(p => p.RowVersion).IsRowVersion();

        b.HasIndex(p => p.Codigo).IsUnique();
        b.HasIndex(p => p.Nombre);

        b.HasOne(p => p.Categoria)
            .WithMany()
            .HasForeignKey(p => p.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ProveedorConfiguracion : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> b)
    {
        b.ToTable("Proveedores");
        b.HasKey(p => p.Id);
        b.Property(p => p.Nombre).HasMaxLength(Proveedor.LargoMaximoNombre).IsRequired();
        b.Property(p => p.Rut).HasMaxLength(Proveedor.LargoRut).IsFixedLength().IsRequired();
        b.Property(p => p.Telefono).HasMaxLength(Proveedor.LargoMaximoTelefono);

        b.HasIndex(p => p.Rut).IsUnique(); // CP-27: RUT repetido
        b.HasIndex(p => p.Nombre);
    }
}
