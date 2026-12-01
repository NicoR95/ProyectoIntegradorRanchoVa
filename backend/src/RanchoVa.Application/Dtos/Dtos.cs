using RanchoVa.Domain;

namespace RanchoVa.Application.Dtos;

// ---------- Sesión (CU-01) ----------
public record PerfilDto(string NombreUsuario, string NombreCompleto, Rol Rol);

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
