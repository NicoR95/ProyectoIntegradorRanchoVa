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
            consulta = consulta.Where(p => p.Nombre.Contains(t) || p.Documento.Contains(t));
        }

        return consulta.OrderBy(p => p.Nombre).ToListAsync(ct);
    }

    public Task<Proveedor?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Proveedores.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExisteDocumentoAsync(string documento, int? excluirId, CancellationToken ct) =>
        db.Proveedores.AnyAsync(p => p.Documento == documento && p.Id != excluirId, ct);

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

internal sealed class TipoEmpaqueRepositorio(RanchoVaDbContext db) : ITipoEmpaqueRepositorio
{
    public Task<List<TipoEmpaque>> ListarAsync(bool incluirInactivos, CancellationToken ct) =>
        db.TiposEmpaque.AsNoTracking().Where(t => incluirInactivos || t.Activo).OrderBy(t => t.Nombre).ToListAsync(ct);

    public Task<TipoEmpaque?> ObtenerAsync(int id, CancellationToken ct) =>
        db.TiposEmpaque.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct) =>
        db.TiposEmpaque.AnyAsync(t => t.Nombre == nombre && t.Id != excluirId, ct);

    public void Agregar(TipoEmpaque tipo) => db.TiposEmpaque.Add(tipo);
}

internal sealed class RangoEmpaqueRepositorio(RanchoVaDbContext db) : IRangoEmpaqueRepositorio
{
    public Task<List<RangoEmpaque>> ListarAsync(int? productoId, CancellationToken ct) =>
        db.RangosEmpaque.AsNoTracking()
            .Include(r => r.Producto)
            .Include(r => r.TipoEmpaque)
            .Where(r => productoId == null || r.ProductoId == productoId)
            .OrderBy(r => r.Producto!.Nombre).ThenBy(r => r.TipoEmpaque!.Nombre)
            .ToListAsync(ct);

    public Task<RangoEmpaque?> ObtenerAsync(int id, CancellationToken ct) =>
        db.RangosEmpaque.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<RangoEmpaque?> BuscarAsync(int productoId, int tipoEmpaqueId, CancellationToken ct) =>
        db.RangosEmpaque.FirstOrDefaultAsync(r => r.ProductoId == productoId && r.TipoEmpaqueId == tipoEmpaqueId, ct);

    public void Agregar(RangoEmpaque rango) => db.RangosEmpaque.Add(rango);

    public void Eliminar(RangoEmpaque rango) => db.RangosEmpaque.Remove(rango);
}

internal sealed class IngresoMercaderiaRepositorio(RanchoVaDbContext db) : IIngresoMercaderiaRepositorio
{
    public Task<List<IngresoMercaderia>> ListarAsync(int? proveedorId, DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var consulta = Completo(db.IngresosMercaderia.AsNoTracking());

        if (proveedorId is not null)
            consulta = consulta.Where(i => i.ProveedorId == proveedorId);
        if (desde is not null)
        {
            var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(i => i.Fecha >= inicio);
        }
        if (hasta is not null)
        {
            var fin = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(i => i.Fecha < fin);
        }

        return consulta.OrderByDescending(i => i.Fecha).ToListAsync(ct);
    }

    public Task<IngresoMercaderia?> ObtenerAsync(int id, CancellationToken ct) =>
        Completo(db.IngresosMercaderia.AsNoTracking()).FirstOrDefaultAsync(i => i.Id == id, ct);

    public Task<IngresoMercaderia?> ObtenerParaModificarAsync(int id, CancellationToken ct) =>
        Completo(db.IngresosMercaderia).FirstOrDefaultAsync(i => i.Id == id, ct);

    public void Agregar(IngresoMercaderia ingreso) => db.IngresosMercaderia.Add(ingreso);

    private static IQueryable<IngresoMercaderia> Completo(IQueryable<IngresoMercaderia> q) =>
        q.Include(i => i.Proveedor)
         .Include(i => i.FacturaProveedor)
         .Include(i => i.Lineas).ThenInclude(l => l.Producto)
         .Include(i => i.Lineas).ThenInclude(l => l.TipoEmpaque)
         .AsSplitQuery();
}

internal sealed class AvisoRepositorio(RanchoVaDbContext db) : IAvisoRepositorio
{
    public Task<List<Aviso>> ListarVigentesAsync(DateTime desde, CancellationToken ct) =>
        db.Avisos.AsNoTracking()
            .Where(a => !a.Archivado && (a.Fijado || (a.Tipo == TipoAviso.Tarea && !a.Completado) || a.Fecha >= desde))
            .OrderByDescending(a => a.Fijado).ThenByDescending(a => a.Fecha)
            .Take(200)
            .ToListAsync(ct);

    public Task<Aviso?> ObtenerAsync(int id, CancellationToken ct) => db.Avisos.FirstOrDefaultAsync(a => a.Id == id, ct);

    public void Agregar(Aviso aviso) => db.Avisos.Add(aviso);
}

internal sealed class MovimientoStockRepositorio(RanchoVaDbContext db) : IMovimientoStockRepositorio
{
    public void Agregar(MovimientoStock movimiento) => db.MovimientosStock.Add(movimiento);

    public Task<List<MovimientoStock>> ListarAsync(int? productoId, DateOnly? desde, DateOnly? hasta, TipoMovimiento? tipo, int maximo, CancellationToken ct)
    {
        var consulta = db.MovimientosStock.AsNoTracking().Include(m => m.Producto).AsQueryable();
        if (productoId is not null)
            consulta = consulta.Where(m => m.ProductoId == productoId);
        if (tipo is not null)
            consulta = consulta.Where(m => m.Tipo == tipo);
        if (desde is { } d)
        {
            var inicio = d.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(m => m.Fecha >= inicio);
        }
        if (hasta is { } h)
        {
            var fin = h.AddDays(1).ToDateTime(TimeOnly.MinValue); // incluye todo el día «hasta»
            consulta = consulta.Where(m => m.Fecha < fin);
        }
        return consulta.OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id).Take(maximo).ToListAsync(ct);
    }

    public Task<List<TotalMovimiento>> TotalesPorProductoAsync(DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return db.MovimientosStock.AsNoTracking()
            .Where(m => m.Fecha >= inicio && m.Fecha < fin)
            .GroupBy(m => new { m.ProductoId, m.Tipo })
            .Select(g => new TotalMovimiento(g.Key.ProductoId, g.Key.Tipo, g.Sum(m => m.Cantidad)))
            .ToListAsync(ct);
    }
}

internal sealed class DatosComercioRepositorio(RanchoVaDbContext db) : IDatosComercioRepositorio
{
    public Task<DatosComercio?> ObtenerAsync(CancellationToken ct) =>
        db.DatosComercio.FirstOrDefaultAsync(d => d.Id == DatosComercio.IdUnico, ct);
}

internal sealed class ClienteRepositorio(RanchoVaDbContext db) : IClienteRepositorio
{
    public Task<Cliente?> ObtenerAsync(int id, CancellationToken ct) =>
        db.Clientes.Include(c => c.Convenio).FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Cliente?> ObtenerPorCedulaAsync(string cedula, CancellationToken ct) =>
        db.Clientes.FirstOrDefaultAsync(c => c.Cedula == cedula, ct);

    public Task<List<Cliente>> BuscarAsync(string texto, CancellationToken ct)
    {
        // Si escriben la cédula con puntos o guion, se busca solo por los dígitos.
        var digitos = new string(texto.Where(char.IsAsciiDigit).ToArray());
        return db.Clientes.AsNoTracking().Include(c => c.Convenio)
            .Where(c => c.Activo && (
                (digitos.Length >= 3 && c.Cedula.Contains(digitos)) ||
                c.Nombre.Contains(texto) || c.Apellido.Contains(texto)))
            .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)
            .Take(10)
            .ToListAsync(ct);
    }

    public Task<List<Cliente>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct)
    {
        var consulta = db.Clientes.AsNoTracking().Include(c => c.Convenio).Where(c => incluirInactivos || c.Activo);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            var digitos = new string(t.Where(char.IsAsciiDigit).ToArray());
            consulta = consulta.Where(c => (digitos.Length >= 3 && c.Cedula.Contains(digitos)) || c.Nombre.Contains(t) || c.Apellido.Contains(t));
        }
        return consulta.OrderBy(c => c.Apellido).ThenBy(c => c.Nombre).Take(500).ToListAsync(ct);
    }

    public void Agregar(Cliente cliente) => db.Clientes.Add(cliente);
}

internal sealed class DescuentoRepositorio(RanchoVaDbContext db) : IDescuentoRepositorio
{
    public Task<List<Descuento>> ListarAsync(TipoDescuento? tipo, CancellationToken ct) =>
        db.Descuentos.AsNoTracking().Where(d => tipo == null || d.Tipo == tipo)
            .OrderByDescending(d => d.Activo).ThenBy(d => d.Nombre).ToListAsync(ct);

    public Task<Descuento?> ObtenerAsync(int id, CancellationToken ct) => db.Descuentos.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<Descuento?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct) =>
        db.Descuentos.FirstOrDefaultAsync(d => d.Tipo == TipoDescuento.Cupon && d.Codigo == codigo, ct);

    public Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct) =>
        db.Descuentos.AnyAsync(d => d.Codigo == codigo && d.Id != excluirId, ct);

    public Task<List<Descuento>> ListarPromocionesActivasAsync(CancellationToken ct) =>
        db.Descuentos.AsNoTracking().Where(d => d.Tipo == TipoDescuento.Promocion && d.Activo).ToListAsync(ct);

    public void Agregar(Descuento descuento) => db.Descuentos.Add(descuento);
}

internal sealed class CajaRepositorio(RanchoVaDbContext db) : ICajaRepositorio
{
    public Task<Caja?> ObtenerAbiertaAsync(CancellationToken ct) =>
        db.Cajas.FirstOrDefaultAsync(c => c.Estado == EstadoCaja.Abierta, ct);

    public Task<Caja?> ObtenerAsync(int id, CancellationToken ct) => db.Cajas.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<List<Caja>> ListarAsync(int cantidad, CancellationToken ct) =>
        db.Cajas.AsNoTracking().OrderByDescending(c => c.FechaApertura).Take(cantidad).ToListAsync(ct);

    public async Task<TotalesCaja> TotalesAsync(int cajaId, CancellationToken ct)
    {
        var porMedio = await db.Ventas.AsNoTracking()
            .Where(v => v.CajaId == cajaId)
            .GroupBy(v => v.Medio)
            .Select(g => new { Medio = g.Key, Cantidad = g.Count(), Total = g.Sum(v => v.Total) })
            .ToListAsync(ct);

        decimal Total(MedioPago medio) => porMedio.Where(x => x.Medio == medio).Sum(x => x.Total);

        // RN-06: las anulaciones descuentan de la caja abierta cuando se anuló, no de la caja de la venta.
        var anuladas = await db.Ventas.AsNoTracking()
            .Where(v => v.CajaAnulacionId == cajaId)
            .Select(v => new { v.Medio, v.Total })
            .ToListAsync(ct);
        var salidas = await db.SalidasCaja.AsNoTracking().Where(s => s.CajaId == cajaId).SumAsync(s => (decimal?)s.Importe, ct) ?? 0;

        return new TotalesCaja(porMedio.Sum(x => x.Cantidad), Total(MedioPago.Efectivo), Total(MedioPago.Debito), Total(MedioPago.Transferencia),
            salidas,
            anuladas.Where(a => a.Medio == MedioPago.Efectivo).Sum(a => a.Total),
            anuladas.Sum(a => a.Total),
            anuladas.Count);
    }

    public void Agregar(Caja caja) => db.Cajas.Add(caja);

    public Task<List<SalidaCaja>> ListarSalidasAsync(int cajaId, CancellationToken ct) =>
        db.SalidasCaja.AsNoTracking().Include(s => s.Usuario).Where(s => s.CajaId == cajaId).OrderByDescending(s => s.Fecha).ToListAsync(ct);

    public void AgregarSalida(SalidaCaja salida) => db.SalidasCaja.Add(salida);
}

internal sealed class VentaRepositorio(RanchoVaDbContext db) : IVentaRepositorio
{
    public Task<List<Venta>> ListarAsync(int? cajaId, DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var consulta = Completa(db.Ventas.AsNoTracking());
        if (cajaId is not null)
            consulta = consulta.Where(v => v.CajaId == cajaId);
        if (desde is not null)
        {
            var inicio = desde.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(v => v.Fecha >= inicio);
        }
        if (hasta is not null)
        {
            var fin = hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(v => v.Fecha < fin);
        }
        return consulta.OrderByDescending(v => v.Id).Take(200).ToListAsync(ct);
    }

    public Task<Venta?> ObtenerAsync(int numero, CancellationToken ct) =>
        Completa(db.Ventas.AsNoTracking()).FirstOrDefaultAsync(v => v.Id == numero, ct);

    public Task<Venta?> ObtenerParaModificarAsync(int numero, CancellationToken ct) =>
        Completa(db.Ventas).FirstOrDefaultAsync(v => v.Id == numero, ct);

    public void Agregar(Venta venta) => db.Ventas.Add(venta);

    private static IQueryable<Venta> Completa(IQueryable<Venta> q) =>
        q.Include(v => v.Cajero)
         .Include(v => v.Cliente)
         .Include(v => v.Lineas).ThenInclude(l => l.Producto)
         .AsSplitQuery();
}
