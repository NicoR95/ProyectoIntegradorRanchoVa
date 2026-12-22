namespace RanchoVa.Domain;

/// <summary>Unidad en la que se vende un producto (RN-12).</summary>
public enum UnidadMedida
{
    Unidad = 1,
    Kg = 2
}

/// <summary>Rol del usuario. El Administrador tiene además todos los permisos del Cajero.</summary>
public enum Rol
{
    Administrador = 1,
    Cajero = 2
}

/// <summary>Medio con el que se paga una factura de proveedor (CU-23).</summary>
public enum MedioPagoProveedor
{
    Efectivo = 1,
    Transferencia = 2
}

/// <summary>Estado de una factura de proveedor según sus pagos (RN-18). No se guarda: se calcula.</summary>
public enum EstadoFactura
{
    Pendiente = 1,
    PagoParcial = 2,
    Pagada = 3
}

/// <summary>De dónde viene la mercadería (CU-05). Solo la compra en el mercado lleva costo de logística (RN-14).</summary>
public enum OrigenIngreso
{
    CompraMercado = 1,
    EntregaProveedor = 2
}

/// <summary>Tipo de movimiento de stock (CU-19). Cada cambio de stock deja un movimiento.</summary>
public enum TipoMovimiento
{
    Ingreso = 1,
    Merma = 2,
    Ajuste = 3,
    Venta = 4,
    AnulacionVenta = 5
}

/// <summary>Medio de pago de una venta (RN-05). La cuenta corriente (fiado) se suma con CU-20 y CU-21.</summary>
public enum MedioPago
{
    Efectivo = 1,
    Debito = 2,
    Transferencia = 3
}

/// <summary>Estado de la caja (RN-07, RN-08).</summary>
public enum EstadoCaja
{
    Abierta = 1,
    Cerrada = 2,
    CerradaConDiferencia = 3
}

/// <summary>
/// Cómo se identifica un proveedor: las empresas con su RUT y los productores familiares, que muchas
/// veces no tienen RUT, con su cédula de identidad.
/// </summary>
public enum TipoDocumento
{
    Rut = 1,
    Cedula = 2
}

/// <summary>
/// Turnos de reposición en los que se revisa la mercadería y se anotan las mermas (RNF-08):
/// antes de abrir, a media tarde y al cerrar.
/// </summary>
public enum TurnoReposicion
{
    Apertura = 1,
    MediaTarde = 2,
    Cierre = 3
}

/// <summary>Motivo de una merma (RN-09). «Otro» exige un comentario.</summary>
public enum MotivoMerma
{
    Deterioro = 1,
    Rotura = 2,
    Vencimiento = 3,
    Otro = 4
}

/// <summary>
/// Estado de un ingreso de mercadería. El Cajero recibe la mercadería sin costos: el stock entra igual
/// y el ingreso queda con los costos pendientes hasta que el Administrador los completa (RN-21).
/// </summary>
public enum EstadoIngreso
{
    Completo = 1,
    CostosPendientes = 2
}

/// <summary>Tipos de aviso del canal interno (RF-16): notas, tareas, cambios de precio y novedades o tips.</summary>
public enum TipoAviso
{
    Nota = 1,
    Tarea = 2,
    CambioPrecio = 3,
    Novedad = 4
}

/// <summary>
/// Tipos de descuento (RN-22): promoción del día para todos o para clientes registrados, cupón con código
/// (general o para un cliente) y convenio con una empresa (gimnasio, cooperativa, etc.) asignado al cliente.
/// </summary>
public enum TipoDescuento
{
    Promocion = 1,
    Cupon = 2,
    Convenio = 3
}

/// <summary>Días de la semana en que rige un descuento. Ninguno = todos los días.</summary>
[Flags]
public enum DiasSemana
{
    Ninguno = 0,
    Lunes = 1,
    Martes = 2,
    Miercoles = 4,
    Jueves = 8,
    Viernes = 16,
    Sabado = 32,
    Domingo = 64
}

/// <summary>Estado de una venta (RN-06): las ventas anuladas no se borran.</summary>
public enum EstadoVenta
{
    Confirmada = 1,
    Anulada = 2
}

/// <summary>Categoría de una salida de caja (CU-10).</summary>
public enum CategoriaSalida
{
    PagoProveedor = 1,
    Gasto = 2,
    Retiro = 3,
    Otro = 4
}
