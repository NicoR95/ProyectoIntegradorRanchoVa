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
