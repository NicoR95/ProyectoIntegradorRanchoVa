using RanchoVa.Domain;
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
    Task<bool> ExisteDocumentoAsync(string documento, int? excluirId, CancellationToken ct);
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

public interface ITipoEmpaqueRepositorio
{
    Task<List<TipoEmpaque>> ListarAsync(bool incluirInactivos, CancellationToken ct);
    Task<TipoEmpaque?> ObtenerAsync(int id, CancellationToken ct);
    Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct);
    void Agregar(TipoEmpaque tipo);
}

public interface IRangoEmpaqueRepositorio
{
    Task<List<RangoEmpaque>> ListarAsync(int? productoId, CancellationToken ct);
    Task<RangoEmpaque?> ObtenerAsync(int id, CancellationToken ct);
    Task<RangoEmpaque?> BuscarAsync(int productoId, int tipoEmpaqueId, CancellationToken ct);
    void Agregar(RangoEmpaque rango);
    void Eliminar(RangoEmpaque rango);
}

public interface IIngresoMercaderiaRepositorio
{
    Task<List<IngresoMercaderia>> ListarAsync(int? proveedorId, DateOnly? desde, DateOnly? hasta, CancellationToken ct);
    Task<IngresoMercaderia?> ObtenerAsync(int id, CancellationToken ct);

    /// <summary>Con seguimiento de cambios, para completar costos o asociar la factura (RN-21).</summary>
    Task<IngresoMercaderia?> ObtenerParaModificarAsync(int id, CancellationToken ct);

    void Agregar(IngresoMercaderia ingreso);
}

public interface IMovimientoStockRepositorio
{
    void Agregar(MovimientoStock movimiento);

    /// <summary>CU-19: historial filtrado por producto, período y tipo, del más reciente al más antiguo.</summary>
    Task<List<MovimientoStock>> ListarAsync(int? productoId, DateOnly? desde, DateOnly? hasta, TipoMovimiento? tipo, int maximo, CancellationToken ct);

    /// <summary>CU-17: suma de cantidades por producto y tipo de movimiento en el período (para el reporte de stock).</summary>
    Task<List<TotalMovimiento>> TotalesPorProductoAsync(DateOnly desde, DateOnly hasta, CancellationToken ct);
}

/// <summary>Cantidad neta (con signo) de un tipo de movimiento para un producto en un período.</summary>
public record TotalMovimiento(int ProductoId, TipoMovimiento Tipo, decimal Cantidad);

public interface IDatosComercioRepositorio
{
    Task<DatosComercio?> ObtenerAsync(CancellationToken ct);
}

public interface IClienteRepositorio
{
    Task<Cliente?> ObtenerAsync(int id, CancellationToken ct);
    Task<Cliente?> ObtenerPorCedulaAsync(string cedula, CancellationToken ct);

    /// <summary>Por cédula, nombre o apellido; para el buscador de la caja.</summary>
    Task<List<Cliente>> BuscarAsync(string texto, CancellationToken ct);

    /// <summary>CU-13: lista completa para la gestión de clientes.</summary>
    Task<List<Cliente>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct);

    void Agregar(Cliente cliente);
}

/// <summary>Totales de una caja por medio de pago (RN-08).</summary>
/// <summary>
/// Totales de una caja. Las ventas cuentan en la caja donde se hicieron; las anulaciones y salidas, en la caja
/// abierta cuando se registraron (RN-06, RN-08).
/// </summary>
public record TotalesCaja(int CantidadVentas, decimal Efectivo, decimal Debito, decimal Transferencia,
    decimal Salidas = 0, decimal AnulacionesEfectivo = 0, decimal Anulaciones = 0, int CantidadAnuladas = 0)
{
    /// <summary>RN-08: lo que entra y sale de efectivo en la caja.</summary>
    public decimal EfectivoNeto => Efectivo - Salidas - AnulacionesEfectivo;
}

public interface ICajaRepositorio
{
    /// <summary>La caja abierta (con seguimiento de cambios), o null si no hay ninguna (RN-07).</summary>
    Task<Caja?> ObtenerAbiertaAsync(CancellationToken ct);

    Task<Caja?> ObtenerAsync(int id, CancellationToken ct);
    Task<List<Caja>> ListarAsync(int cantidad, CancellationToken ct);
    Task<TotalesCaja> TotalesAsync(int cajaId, CancellationToken ct);
    void Agregar(Caja caja);

    Task<List<SalidaCaja>> ListarSalidasAsync(int cajaId, CancellationToken ct);
    void AgregarSalida(SalidaCaja salida);
}

public interface IVentaRepositorio
{
    Task<List<Venta>> ListarAsync(int? cajaId, DateOnly? desde, DateOnly? hasta, CancellationToken ct);
    Task<Venta?> ObtenerAsync(int numero, CancellationToken ct);

    /// <summary>Con seguimiento de cambios y sus productos, para anular (CU-08).</summary>
    Task<Venta?> ObtenerParaModificarAsync(int numero, CancellationToken ct);
    void Agregar(Venta venta);
}

public interface IDescuentoRepositorio
{
    Task<List<Descuento>> ListarAsync(TipoDescuento? tipo, CancellationToken ct);
    Task<Descuento?> ObtenerAsync(int id, CancellationToken ct);
    Task<Descuento?> ObtenerPorCodigoAsync(string codigo, CancellationToken ct);
    Task<bool> ExisteCodigoAsync(string codigo, int? excluirId, CancellationToken ct);

    /// <summary>Promociones activas (la vigencia por fecha y día se controla en el dominio).</summary>
    Task<List<Descuento>> ListarPromocionesActivasAsync(CancellationToken ct);

    void Agregar(Descuento descuento);
}

public interface IAvisoRepositorio
{
    /// <summary>Avisos no archivados: los fijados, las tareas pendientes y lo demás desde la fecha indicada.</summary>
    Task<List<Aviso>> ListarVigentesAsync(DateTime desde, CancellationToken ct);
    Task<Aviso?> ObtenerAsync(int id, CancellationToken ct);
    void Agregar(Aviso aviso);
}

public interface IUnidadDeTrabajo
{
    /// <summary>Guarda todos los cambios en una única transacción.</summary>
    Task GuardarAsync(CancellationToken ct);
}
