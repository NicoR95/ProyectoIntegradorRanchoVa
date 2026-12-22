using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RanchoVa.Domain;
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
        b.Property(p => p.PesoPromedioPieza).HasPrecision(8, 3); // RN-16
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
        b.Property(p => p.TipoDocumento).HasConversion<string>().HasMaxLength(10).HasDefaultValue(TipoDocumento.Rut);
        // RUT de 12 dígitos o cédula de 8: ya no es de largo fijo.
        b.Property(p => p.Documento).HasMaxLength(Proveedor.LargoMaximoDocumento).IsRequired();
        b.Ignore(p => p.EsProductor);
        b.Property(p => p.Telefono).HasMaxLength(Proveedor.LargoMaximoTelefono);

        b.HasIndex(p => p.Documento).IsUnique(); // CP-27 y CP-80: documento repetido
        b.HasIndex(p => p.Nombre);
    }
}

internal sealed class FacturaProveedorConfiguracion : IEntityTypeConfiguration<FacturaProveedor>
{
    public void Configure(EntityTypeBuilder<FacturaProveedor> b)
    {
        b.ToTable("FacturasProveedor");
        b.HasKey(f => f.Id);
        b.Property(f => f.Numero).HasMaxLength(FacturaProveedor.LargoMaximoNumero).IsRequired();
        b.Property(f => f.Importe).HasPrecision(12, 2);
        b.Property(f => f.ArchivoNombre).HasMaxLength(100);
        b.Property(f => f.ArchivoClave).HasMaxLength(200);
        b.Property(f => f.ArchivoTipo).HasMaxLength(50);

        // Saldo, total pagado y estado se calculan (RN-18): no son columnas.
        b.Ignore(f => f.Saldo);
        b.Ignore(f => f.TotalPagado);
        b.Ignore(f => f.Estado);

        b.HasIndex(f => new { f.ProveedorId, f.Numero }).IsUnique(); // CP-52
        b.HasIndex(f => f.Fecha);

        b.HasOne(f => f.Proveedor)
            .WithMany()
            .HasForeignKey(f => f.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(f => f.Pagos)
            .WithOne()
            .HasForeignKey(p => p.FacturaProveedorId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Navigation(f => f.Pagos).UsePropertyAccessMode(PropertyAccessMode.Field); // usa la lista privada _pagos
    }
}

internal sealed class PagoProveedorConfiguracion : IEntityTypeConfiguration<PagoProveedor>
{
    public void Configure(EntityTypeBuilder<PagoProveedor> b)
    {
        b.ToTable("PagosProveedor");
        b.HasKey(p => p.Id);
        b.Property(p => p.Importe).HasPrecision(12, 2);
        b.Property(p => p.Medio).HasConversion<string>().HasMaxLength(20);
        b.Property(p => p.Referencia).HasMaxLength(PagoProveedor.LargoMaximoReferencia);
    }
}

internal sealed class TipoEmpaqueConfiguracion : IEntityTypeConfiguration<TipoEmpaque>
{
    public void Configure(EntityTypeBuilder<TipoEmpaque> b)
    {
        b.ToTable("TiposEmpaque");
        b.HasKey(t => t.Id);
        b.Property(t => t.Nombre).HasMaxLength(TipoEmpaque.LargoMaximoNombre).IsRequired();
        b.Property(t => t.TarifaFlete).HasPrecision(12, 2);
        b.HasIndex(t => t.Nombre).IsUnique();

        // Empaques con que se compra en el mercado (CU-24). Tarifas en 0: el Administrador las carga.
        // Solo cajones y bolsas grandes cuentan como bulto para el comprador (RN-14).
        b.HasData(
            new { Id = 1, Nombre = "Cajón", TarifaFlete = 0m, CuentaComoBulto = true, Activo = true },
            new { Id = 2, Nombre = "Bolsa grande", TarifaFlete = 0m, CuentaComoBulto = true, Activo = true },
            new { Id = 3, Nombre = "Plancha", TarifaFlete = 0m, CuentaComoBulto = false, Activo = true },
            new { Id = 4, Nombre = "Malla", TarifaFlete = 0m, CuentaComoBulto = false, Activo = true },
            new { Id = 5, Nombre = "Bolsa chica", TarifaFlete = 0m, CuentaComoBulto = false, Activo = true });
    }
}

internal sealed class RangoEmpaqueConfiguracion : IEntityTypeConfiguration<RangoEmpaque>
{
    public void Configure(EntityTypeBuilder<RangoEmpaque> b)
    {
        b.ToTable("RangosEmpaque");
        b.HasKey(r => r.Id);
        b.Property(r => r.PesoMinimo).HasPrecision(10, 3);
        b.Property(r => r.PesoMaximo).HasPrecision(10, 3);
        b.Ignore(r => r.PesoPromedio);
        b.HasIndex(r => new { r.ProductoId, r.TipoEmpaqueId }).IsUnique(); // un rango por producto y empaque

        b.HasOne(r => r.Producto).WithMany().HasForeignKey(r => r.ProductoId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.TipoEmpaque).WithMany().HasForeignKey(r => r.TipoEmpaqueId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IngresoMercaderiaConfiguracion : IEntityTypeConfiguration<IngresoMercaderia>
{
    public void Configure(EntityTypeBuilder<IngresoMercaderia> b)
    {
        b.ToTable("IngresosMercaderia");
        b.HasKey(i => i.Id);
        b.Property(i => i.Origen).HasConversion<string>().HasMaxLength(20);
        b.Property(i => i.TarifaComprador).HasPrecision(12, 2);
        b.Property(i => i.Observacion).HasMaxLength(IngresoMercaderia.LargoMaximoObservacion);
        // Los ingresos ya registrados quedan como completos (RN-21).
        b.Property(i => i.Estado).HasConversion<string>().HasMaxLength(20).HasDefaultValue(EstadoIngreso.Completo);
        b.Ignore(i => i.FacturaPendiente);
        b.Ignore(i => i.TotalMercaderia);
        b.Ignore(i => i.TotalLogistica);
        b.Ignore(i => i.Total);
        b.HasIndex(i => i.Fecha);

        b.HasOne(i => i.Proveedor).WithMany().HasForeignKey(i => i.ProveedorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(i => i.FacturaProveedor).WithMany().HasForeignKey(i => i.FacturaProveedorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(i => i.UsuarioId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(i => i.Lineas).WithOne().HasForeignKey(l => l.IngresoMercaderiaId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(i => i.Lineas).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class LineaIngresoConfiguracion : IEntityTypeConfiguration<LineaIngreso>
{
    public void Configure(EntityTypeBuilder<LineaIngreso> b)
    {
        b.ToTable("LineasIngreso");
        b.HasKey(l => l.Id);
        b.Property(l => l.PrecioPorEmpaque).HasPrecision(12, 2);
        b.Property(l => l.Cantidad).HasPrecision(12, 3);
        b.Property(l => l.CostoMercaderia).HasPrecision(12, 2);
        b.Property(l => l.TarifaFleteAplicada).HasPrecision(12, 2);
        b.Property(l => l.TarifaCompradorAplicada).HasPrecision(12, 2);
        b.Property(l => l.CostoFlete).HasPrecision(12, 2);
        b.Property(l => l.CostoComprador).HasPrecision(12, 2);
        b.Property(l => l.CostoUnitario).HasPrecision(12, 2);
        b.Ignore(l => l.CostoTotal);

        b.HasOne(l => l.Producto).WithMany().HasForeignKey(l => l.ProductoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(l => l.TipoEmpaque).WithMany().HasForeignKey(l => l.TipoEmpaqueId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MovimientoStockConfiguracion : IEntityTypeConfiguration<MovimientoStock>
{
    public void Configure(EntityTypeBuilder<MovimientoStock> b)
    {
        b.ToTable("MovimientosStock");
        b.HasKey(m => m.Id);
        b.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(20);
        b.Property(m => m.Cantidad).HasPrecision(12, 3);
        b.Property(m => m.StockResultante).HasPrecision(12, 3);
        b.Property(m => m.Detalle).HasMaxLength(MovimientoStock.LargoMaximoDetalle).IsRequired();
        b.Property(m => m.Turno).HasConversion<string>().HasMaxLength(20);
        b.Property(m => m.Motivo).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(m => new { m.ProductoId, m.Fecha });
        b.HasIndex(m => new { m.Tipo, m.Fecha }); // CU-19: filtro por tipo y período

        b.HasOne(m => m.Producto).WithMany().HasForeignKey(m => m.ProductoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.IngresoMercaderia).WithMany().HasForeignKey(m => m.IngresoMercaderiaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.Venta).WithMany().HasForeignKey(m => m.VentaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(m => m.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CajaConfiguracion : IEntityTypeConfiguration<Caja>
{
    public void Configure(EntityTypeBuilder<Caja> b)
    {
        b.ToTable("Cajas");
        b.HasKey(c => c.Id);
        b.Property(c => c.Estado).HasConversion<string>().HasMaxLength(25);
        b.Property(c => c.MontoInicial).HasPrecision(12, 2);
        b.Property(c => c.EfectivoEsperado).HasPrecision(12, 2);
        b.Property(c => c.EfectivoContado).HasPrecision(12, 2);
        b.Property(c => c.Diferencia).HasPrecision(12, 2);
        b.Property(c => c.Comentario).HasMaxLength(Caja.LargoMaximoComentario);
        b.Ignore(c => c.EstaAbierta);

        // RN-07: la base de datos tampoco permite dos cajas abiertas, aunque dos personas aprieten "Abrir" a la vez.
        b.HasIndex(c => c.Estado).IsUnique().HasFilter("[Estado] = 'Abierta'");

        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioAperturaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.UsuarioCierreId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VentaConfiguracion : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> b)
    {
        b.ToTable("Ventas");
        b.HasKey(v => v.Id);
        b.Property(v => v.Medio).HasConversion<string>().HasMaxLength(20);
        b.Property(v => v.Total).HasPrecision(12, 2);
        b.Property(v => v.Entregado).HasPrecision(12, 2);
        b.Property(v => v.Vuelto).HasPrecision(12, 2);
        // Las ventas ya registradas quedan como confirmadas (RN-06).
        b.Property(v => v.Estado).HasConversion<string>().HasMaxLength(20).HasDefaultValue(EstadoVenta.Confirmada);
        b.Property(v => v.MotivoAnulacion).HasMaxLength(Venta.LargoMaximoMotivo);
        b.HasOne<Caja>().WithMany().HasForeignKey(v => v.CajaAnulacionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(v => v.UsuarioAnulacionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(v => v.Fecha);

        b.HasOne<Caja>().WithMany().HasForeignKey(v => v.CajaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(v => v.Cajero).WithMany().HasForeignKey(v => v.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(v => v.Cliente).WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(v => v.Lineas).WithOne().HasForeignKey(l => l.VentaId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(v => v.Lineas).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class LineaVentaConfiguracion : IEntityTypeConfiguration<LineaVenta>
{
    public void Configure(EntityTypeBuilder<LineaVenta> b)
    {
        b.ToTable("LineasVenta");
        b.HasKey(l => l.Id);
        b.Property(l => l.Cantidad).HasPrecision(12, 3);
        b.Property(l => l.PrecioUnitario).HasPrecision(12, 2);
        b.Property(l => l.CostoUnitario).HasPrecision(12, 2);
        b.Property(l => l.Importe).HasPrecision(12, 2);
        b.Property(l => l.DescuentoNombre).HasMaxLength(Descuento.LargoMaximoNombre);
        b.Property(l => l.PorcentajeDescuento).HasPrecision(5, 2);
        b.Property(l => l.ImporteDescuento).HasPrecision(12, 2);
        b.HasOne<Descuento>().WithMany().HasForeignKey(l => l.DescuentoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(l => l.Producto).WithMany().HasForeignKey(l => l.ProductoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ClienteConfiguracion : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> b)
    {
        b.ToTable("Clientes");
        b.HasKey(c => c.Id);
        b.Property(c => c.Cedula).HasMaxLength(8).IsFixedLength().IsRequired();
        b.Property(c => c.Nombre).HasMaxLength(Cliente.LargoMaximoNombre).IsRequired();
        b.Property(c => c.Apellido).HasMaxLength(Cliente.LargoMaximoNombre).IsRequired();
        b.Property(c => c.Telefono).HasMaxLength(Cliente.LargoMaximoTelefono);
        b.Property(c => c.Email).HasMaxLength(Cliente.LargoMaximoEmail);
        b.HasOne(c => c.Convenio).WithMany().HasForeignKey(c => c.ConvenioId).OnDelete(DeleteBehavior.Restrict);
        b.Ignore(c => c.NombreCompleto);
        b.HasIndex(c => c.Cedula).IsUnique(); // RN-10
    }
}

internal sealed class DatosComercioConfiguracion : IEntityTypeConfiguration<DatosComercio>
{
    public void Configure(EntityTypeBuilder<DatosComercio> b)
    {
        b.ToTable("DatosComercio");
        b.HasKey(d => d.Id);
        b.Property(d => d.Id).ValueGeneratedNever();
        b.Property(d => d.NombreFantasia).HasMaxLength(60).IsRequired();
        b.Property(d => d.RazonSocial).HasMaxLength(150).IsRequired();
        b.Property(d => d.Rut).HasMaxLength(12).IsFixedLength().IsRequired();
        b.Property(d => d.Direccion).HasMaxLength(150).IsRequired();
        b.Property(d => d.Telefono).HasMaxLength(30).IsRequired();
        b.Property(d => d.MensajePie).HasMaxLength(100);

        // Datos iniciales del comprobante interno (CU-25); el Administrador los puede cambiar desde la app.
        b.HasData(new
        {
            Id = DatosComercio.IdUnico,
            NombreFantasia = "RanchoVa!",
            RazonSocial = "Sergio Nicolás Repetto Pérez y Pérez Ferreiro María Yanet",
            Rut = "020610010012",
            Direccion = "Cristóbal Cendán entre Wilson Ferreira y Eudoro Melo",
            Telefono = "099 217 633",
            MensajePie = "¡Gracias por su compra!"
        });
    }
}

internal sealed class AvisoConfiguracion : IEntityTypeConfiguration<Aviso>
{
    public void Configure(EntityTypeBuilder<Aviso> b)
    {
        b.ToTable("Avisos");
        b.HasKey(a => a.Id);
        b.Property(a => a.Tipo).HasConversion<string>().HasMaxLength(20);
        b.Property(a => a.Titulo).HasMaxLength(Aviso.LargoMaximoTitulo).IsRequired();
        b.Property(a => a.Texto).HasMaxLength(Aviso.LargoMaximoTexto);
        b.HasIndex(a => new { a.Archivado, a.Fecha });
        b.HasOne<Usuario>().WithMany().HasForeignKey(a => a.AutorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(a => a.CompletadoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DescuentoConfiguracion : IEntityTypeConfiguration<Descuento>
{
    public void Configure(EntityTypeBuilder<Descuento> b)
    {
        b.ToTable("Descuentos");
        b.HasKey(d => d.Id);
        b.Property(d => d.Tipo).HasConversion<string>().HasMaxLength(20);
        b.Property(d => d.Nombre).HasMaxLength(Descuento.LargoMaximoNombre).IsRequired();
        b.Property(d => d.Porcentaje).HasPrecision(5, 2);
        b.Property(d => d.Dias).HasConversion<int>();
        b.Property(d => d.Codigo).HasMaxLength(Descuento.LargoMaximoCodigo);
        b.HasIndex(d => d.Codigo).IsUnique().HasFilter("[Codigo] IS NOT NULL"); // CP-88: código de cupón repetido
        b.HasIndex(d => new { d.Tipo, d.Activo });
        b.HasOne<Categoria>().WithMany().HasForeignKey(d => d.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Producto>().WithMany().HasForeignKey(d => d.ProductoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Cliente>().WithMany().HasForeignKey(d => d.ClienteId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SalidaCajaConfiguracion : IEntityTypeConfiguration<SalidaCaja>
{
    public void Configure(EntityTypeBuilder<SalidaCaja> b)
    {
        b.ToTable("SalidasCaja");
        b.HasKey(s => s.Id);
        b.Property(s => s.Categoria).HasConversion<string>().HasMaxLength(20);
        b.Property(s => s.Concepto).HasMaxLength(SalidaCaja.LargoMaximoConcepto).IsRequired();
        b.Property(s => s.Importe).HasPrecision(12, 2);
        b.HasIndex(s => s.CajaId);
        b.HasOne<Caja>().WithMany().HasForeignKey(s => s.CajaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.Usuario).WithMany().HasForeignKey(s => s.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}
