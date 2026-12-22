using RanchoVa.Domain;

namespace RanchoVa.Application.Dtos;

// ---------- Sesión (CU-01) ----------
public record PerfilDto(string NombreUsuario, string NombreCompleto, Rol Rol);

public record IniciarSesionDto(string NombreUsuario, string Contrasena);

/// <summary>Primer ingreso: el usuario confirma la contraseña temporal y elige la definitiva (CU-01, flujo 2b).</summary>
public record NuevaContrasenaDto(string NombreUsuario, string ContrasenaTemporal, string ContrasenaNueva);

/// <summary>
/// Resultado del inicio de sesión. Si <see cref="DebeCambiarContrasena"/> es true no se entrega token:
/// primero hay que elegir la contraseña definitiva.
/// </summary>
public record ResultadoSesionDto(bool DebeCambiarContrasena, string? Token, DateTime? ExpiraEn, PerfilDto? Perfil);

// ---------- Categorías (CU-03) ----------
public record CategoriaDto(int Id, string Nombre, bool Activa);

public record GuardarCategoriaDto(string Nombre);

// ---------- Productos (CU-03) ----------
public record ProductoDto(
    int Id,
    string Codigo,
    string Nombre,
    int CategoriaId,
    string Categoria,
    UnidadMedida Unidad,
    decimal PrecioVenta,
    decimal? CostoReferencia,
    decimal? Margen,
    decimal StockActual,
    decimal StockMinimo,
    bool BajoMinimo,
    bool Activo,
    decimal? PesoPromedioPieza = null);

public record CrearProductoDto(
    string Codigo,
    string Nombre,
    int CategoriaId,
    UnidadMedida Unidad,
    decimal PrecioVenta,
    decimal StockMinimo,
    decimal? PesoPromedioPieza = null);

public record ActualizarProductoDto(
    string Nombre,
    int CategoriaId,
    decimal PrecioVenta,
    decimal StockMinimo,
    decimal? PesoPromedioPieza = null);

// ---------- Usuarios (CU-02) ----------
public record UsuarioDto(
    int Id,
    string NombreUsuario,
    string NombreCompleto,
    Rol Rol,
    bool Activo,
    bool DebeCambiarContrasena,
    DateTime FechaAlta,
    DateTime? UltimoIngreso);

/// <summary>Flujo básico de CU-02: el Administrador ingresa nombre, usuario, rol y contraseña temporal.</summary>
public record CrearUsuarioDto(string NombreUsuario, string NombreCompleto, Rol Rol, string ContrasenaTemporal);

/// <summary>Flujo 1a de CU-02: el nombre de usuario no se cambia, porque identifica a la persona en el historial.</summary>
public record ActualizarUsuarioDto(string NombreCompleto, Rol Rol);

public record RestablecerContrasenaDto(string ContrasenaTemporal);

// ---------- Proveedores (CU-04) ----------
public record ProveedorDto(int Id, string Nombre, TipoDocumento TipoDocumento, string Documento, string? Telefono, bool Activo);

/// <summary>Documento: RUT para empresas o cédula para productores familiares, según TipoDocumento (RN-20).</summary>
public record GuardarProveedorDto(string Nombre, string Documento, string? Telefono, TipoDocumento TipoDocumento = TipoDocumento.Rut);

// ---------- Facturas y pagos a proveedores (CU-22, CU-23) ----------
public record PagoProveedorDto(int Id, DateTime Fecha, decimal Importe, MedioPagoProveedor Medio, string? Referencia);

public record FacturaProveedorDto(
    int Id,
    int ProveedorId,
    string Proveedor,
    string Numero,
    DateTime Fecha,
    DateOnly? Vencimiento,
    decimal Importe,
    decimal TotalPagado,
    decimal Saldo,
    EstadoFactura Estado,
    bool Vencida,
    bool TieneArchivo,
    string? ArchivoNombre,
    List<PagoProveedorDto> Pagos);

public record CrearFacturaDto(int ProveedorId, string Numero, DateTime Fecha, DateOnly? Vencimiento, decimal Importe);

public record RegistrarPagoDto(DateTime Fecha, decimal Importe, MedioPagoProveedor Medio, string? Referencia);

/// <summary>Filtros de la pantalla Facturas. Las fechas filtran por la fecha de la factura.</summary>
public record FiltroFacturasDto(int? ProveedorId, EstadoFactura? Estado, bool SoloVencidas, DateOnly? Desde, DateOnly? Hasta);

/// <summary>Archivo subido desde la pantalla (foto o PDF de la factura).</summary>
public sealed record ArchivoSubido(string NombreOriginal, long Tamano, Stream Contenido);

/// <summary>Archivo para descargar o ver.</summary>
public sealed record ArchivoDescarga(Stream Contenido, string Tipo, string Nombre);

// ---------- Empaques y rangos de peso (CU-24) ----------
public record TipoEmpaqueDto(int Id, string Nombre, decimal TarifaFlete, bool CuentaComoBulto, bool Activo);

public record GuardarTipoEmpaqueDto(string Nombre, decimal TarifaFlete, bool CuentaComoBulto);

public record RangoEmpaqueDto(int Id, int ProductoId, string Producto, int TipoEmpaqueId, string TipoEmpaque,
    decimal PesoMinimo, decimal PesoMaximo, decimal PesoPromedio);

public record GuardarRangoEmpaqueDto(int ProductoId, int TipoEmpaqueId, decimal PesoMinimo, decimal PesoMaximo);

// ---------- Ingresos de mercadería (CU-05) ----------

/// <summary>
/// Línea del ingreso. Por empaque: TipoEmpaqueId, CantidadEmpaques, PrecioPorEmpaque y Cantidad (kg o unidades).
/// Directa: Cantidad y CostoUnitario. PesoConfirmado: el usuario aceptó un peso fuera del rango (RN-15).
/// </summary>
public record LineaIngresoDto(
    int ProductoId,
    int? TipoEmpaqueId,
    int? CantidadEmpaques,
    decimal? PrecioPorEmpaque,
    decimal Cantidad,
    decimal? CostoUnitario,
    bool PesoConfirmado);

public record CrearIngresoDto(
    int ProveedorId,
    OrigenIngreso Origen,
    DateTime Fecha,
    int? FacturaProveedorId,
    decimal TarifaComprador,
    string? Observacion,
    List<LineaIngresoDto> Lineas,
    bool SinFactura = false);

public record LineaIngresoDetalleDto(
    int ProductoId,
    string Producto,
    UnidadMedida Unidad,
    string? TipoEmpaque,
    int? CantidadEmpaques,
    decimal? PrecioPorEmpaque,
    decimal Cantidad,
    decimal CostoMercaderia,
    decimal CostoFlete,
    decimal CostoComprador,
    decimal CostoUnitario,
    bool FueraDeRango,
    int LineaId = 0);

public record IngresoDto(
    int Id,
    DateTime Fecha,
    int ProveedorId,
    string Proveedor,
    OrigenIngreso Origen,
    int? FacturaProveedorId,
    string? FacturaNumero,
    decimal TarifaComprador,
    string? Observacion,
    decimal TotalMercaderia,
    decimal TotalLogistica,
    decimal Total,
    List<LineaIngresoDetalleDto> Lineas,
    EstadoIngreso Estado = EstadoIngreso.Completo,
    bool FacturaPendiente = false,
    bool SinFactura = false,
    bool CostosVisibles = true);

/// <summary>RN-21: precio de cada línea (por empaque o costo unitario) para completar un ingreso con costos pendientes.</summary>
public record PrecioLineaIngresoDto(int LineaId, decimal Precio);

public record CompletarCostosIngresoDto(decimal TarifaComprador, List<PrecioLineaIngresoDto> Lineas);

// ---------- Datos del comercio (CU-25) ----------
public record DatosComercioDto(string NombreFantasia, string RazonSocial, string Rut, string Direccion, string Telefono, string? MensajePie);

// ---------- Clientes (alta rápida desde la venta; CU-13 completo más adelante) ----------
public record ClienteDto(int Id, string Cedula, string Nombre, string Apellido, string? Telefono, string? Email = null,
    DateOnly? FechaNacimiento = null, int? ConvenioId = null, string? Convenio = null, decimal? ConvenioPorcentaje = null, bool Activo = true);

public record CrearClienteDto(string Cedula, string Nombre, string Apellido, string? Telefono, string? Email = null,
    DateOnly? FechaNacimiento = null, int? ConvenioId = null);

public record ActualizarClienteDto(string Nombre, string Apellido, string? Telefono, string? Email, DateOnly? FechaNacimiento, int? ConvenioId);

// ---------- Caja (CU-09, CU-11) ----------
public record AbrirCajaDto(decimal MontoInicial);

public record CerrarCajaDto(decimal EfectivoContado, string? Comentario);

/// <summary>Estado de la caja con el resumen por medio de pago (RN-08).</summary>
public record CajaDto(
    int Id,
    EstadoCaja Estado,
    DateTime FechaApertura,
    decimal MontoInicial,
    int CantidadVentas,
    decimal VentasEfectivo,
    decimal VentasDebito,
    decimal VentasTransferencia,
    decimal EfectivoEsperado,
    DateTime? FechaCierre,
    decimal? EfectivoContado,
    decimal? Diferencia,
    string? Comentario,
    decimal Salidas = 0,
    decimal AnulacionesEfectivo = 0,
    decimal Anulaciones = 0,
    int CantidadAnuladas = 0);

// ---------- Ventas (CU-07) ----------
public record LineaVentaDto(int ProductoId, decimal Cantidad);

/// <summary>Entregado: solo en efectivo, para calcular el vuelto. Sin cliente es consumidor final.</summary>
public record CrearVentaDto(List<LineaVentaDto> Lineas, int? ClienteId, MedioPago Medio, decimal? Entregado, string? Cupon = null);

public record LineaVentaDetalleDto(string Codigo, string Producto, UnidadMedida Unidad, decimal Cantidad, decimal PrecioUnitario, decimal Importe,
    decimal Descuento = 0, string? DescuentoNombre = null, decimal PorcentajeDescuento = 0);

public record VentaDto(
    int Numero,
    DateTime Fecha,
    int CajaId,
    string Cajero,
    int? ClienteId,
    string? Cliente,
    string? ClienteCedula,
    MedioPago Medio,
    decimal Total,
    decimal? Entregado,
    decimal? Vuelto,
    bool ParaRevision,
    List<LineaVentaDetalleDto> Lineas,
    decimal TotalDescuentos = 0,
    EstadoVenta Estado = EstadoVenta.Confirmada,
    DateTime? FechaAnulacion = null,
    string? MotivoAnulacion = null);

/// <summary>CU-08: el motivo es obligatorio (RN-06).</summary>
public record AnularVentaDto(string Motivo);

// ---------- Salidas de caja (CU-10) ----------
public record SalidaCajaDto(int Id, DateTime Fecha, CategoriaSalida Categoria, string Concepto, decimal Importe, string Usuario);

public record CrearSalidaCajaDto(CategoriaSalida Categoria, string Concepto, decimal Importe);

/// <summary>Lo que se imprime: los datos del comercio vigentes y la venta (RN-19).</summary>
public record ComprobanteDto(DatosComercioDto Comercio, VentaDto Venta);

// ---------- Stock: mermas, ajustes y movimientos (CU-06, CU-18, CU-19) ----------

/// <summary>Una línea de merma: cantidad (kg o unidades) o piezas (RN-16), con su motivo (RN-09).</summary>
public record LineaMermaDto(int ProductoId, decimal? Cantidad, int? Piezas, MotivoMerma Motivo, string? Comentario);

/// <summary>Las mermas de un turno de reposición se registran juntas (RNF-08).</summary>
public record RegistrarMermasDto(TurnoReposicion Turno, List<LineaMermaDto> Lineas);

public record AjusteStockDto(int ProductoId, decimal StockContado, string Motivo);

public record ResultadoAjusteDto(bool HuboCambios, decimal StockAnterior, decimal StockActual, decimal Diferencia, MovimientoDto? Movimiento);

public record MovimientoDto(
    int Id,
    DateTime Fecha,
    TipoMovimiento Tipo,
    int ProductoId,
    string ProductoCodigo,
    string Producto,
    UnidadMedida Unidad,
    decimal Cantidad,
    decimal StockResultante,
    string Usuario,
    string Detalle,
    TurnoReposicion? Turno,
    MotivoMerma? Motivo,
    int? Piezas,
    int? VentaNumero,
    int? IngresoId);

// ---------- Canal interno: avisos, tareas, cambios de precio y novedades (RF-16) ----------

public record AvisoDto(
    int Id,
    TipoAviso Tipo,
    string Titulo,
    string? Texto,
    bool Fijado,
    DateTime Fecha,
    string Autor,
    DateOnly? VenceEl,
    bool Completado,
    string? CompletadoPor,
    DateTime? CompletadoEn);

public record CrearAvisoDto(TipoAviso Tipo, string Titulo, string? Texto, bool Fijado, DateOnly? VenceEl);

// ---------- Descuentos: promociones, cupones y convenios (CU-26, RN-22) ----------

/// <summary>Dias: suma de días (lunes 1, martes 2, miércoles 4, jueves 8, viernes 16, sábado 32, domingo 64). 0 = todos.</summary>
public record DescuentoDto(
    int Id,
    TipoDescuento Tipo,
    string Nombre,
    decimal Porcentaje,
    int? CategoriaId,
    string? Categoria,
    int? ProductoId,
    string? Producto,
    int Dias,
    DateOnly? VigenteDesde,
    DateOnly? VigenteHasta,
    string? Codigo,
    int? ClienteId,
    string? Cliente,
    int? UsosMaximos,
    int Usos,
    bool SoloClientes,
    bool Activo,
    bool RigeHoy);

public record GuardarDescuentoDto(
    TipoDescuento Tipo,
    string Nombre,
    decimal Porcentaje,
    int? CategoriaId,
    int? ProductoId,
    int Dias,
    DateOnly? VigenteDesde,
    DateOnly? VigenteHasta,
    string? Codigo,
    int? ClienteId,
    int? UsosMaximos,
    bool SoloClientes);

/// <summary>Calcula la venta con sus descuentos antes de cobrar, sin guardar nada.</summary>
public record CotizarVentaDto(List<LineaVentaDto> Lineas, int? ClienteId, string? Cupon);

public record LineaCotizadaDto(int ProductoId, string Producto, decimal Cantidad, decimal Importe, decimal Descuento, decimal Porcentaje, string? DescuentoNombre);

public record CotizacionDto(List<LineaCotizadaDto> Lineas, decimal Subtotal, decimal Descuentos, decimal Total, bool CuponAplicado, string? AvisoCupon);

// ---------- Reporte de stock (CU-17, RF-12: existencias, mermas y faltantes) ----------
public record LineaReporteStockDto(
    int ProductoId,
    string Codigo,
    string Nombre,
    string Categoria,
    UnidadMedida Unidad,
    bool Activo,
    decimal StockActual,
    decimal StockMinimo,
    decimal? CostoReferencia,
    decimal PrecioVenta,
    decimal ValorCosto,
    decimal ValorVenta,
    decimal Ingresos,
    decimal Ventas,
    decimal Mermas,
    decimal Ajustes,
    decimal Anulaciones,
    decimal CostoMermas,
    string Estado);

public record ResumenStockDto(
    int Productos,
    decimal ValorCosto,
    decimal ValorVenta,
    int BajoMinimo,
    int Negativos,
    int SinCosto,
    decimal CostoMermas);

public record ReporteStockDto(DateOnly Desde, DateOnly Hasta, DateTime Generado, ResumenStockDto Resumen, List<LineaReporteStockDto> Lineas);

// ---------- Alertas de stock mínimo (CU-12, RF-09) ----------
/// <summary>Nivel: «Negativo» (vendido sin stock, RN-01), «SinStock» (en cero) o «Bajo» (por debajo del mínimo).</summary>
public record AlertaStockDto(
    int ProductoId,
    string Codigo,
    string Nombre,
    string Categoria,
    UnidadMedida Unidad,
    decimal StockActual,
    decimal StockMinimo,
    decimal Faltante,
    string Nivel);
