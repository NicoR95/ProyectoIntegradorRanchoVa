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
    bool Activo);

public record CrearProductoDto(
    string Codigo,
    string Nombre,
    int CategoriaId,
    UnidadMedida Unidad,
    decimal PrecioVenta,
    decimal StockMinimo);

public record ActualizarProductoDto(
    string Nombre,
    int CategoriaId,
    decimal PrecioVenta,
    decimal StockMinimo);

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
public record ProveedorDto(int Id, string Nombre, string Rut, string? Telefono, bool Activo);

public record GuardarProveedorDto(string Nombre, string Rut, string? Telefono);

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
