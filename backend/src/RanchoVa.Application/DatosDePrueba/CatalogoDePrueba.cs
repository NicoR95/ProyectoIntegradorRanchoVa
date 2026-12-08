using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.DatosDePrueba;

/// <summary>Producto del catálogo de ejemplo. Se crea con el constructor del dominio, así cumple las mismas reglas (RN-12).</summary>
public sealed record ProductoDePrueba(
    string Codigo,
    string Nombre,
    int CategoriaId,
    UnidadMedida Unidad,
    decimal PrecioVenta,
    decimal StockMinimo)
{
    public Producto Crear() => new(Codigo, Nombre, CategoriaId, Unidad, PrecioVenta, StockMinimo);
}

/// <summary>
/// Catálogo de ejemplo para desarrollo y demostraciones: productos típicos de las seis categorías.
/// Los precios son orientativos (pesos uruguayos) y se pueden ajustar acá mismo.
/// El stock queda en 0: se carga con el ingreso de mercadería (CU-05).
/// </summary>
public static class CatalogoDePrueba
{
    // Ids de las categorías que crea la migración inicial (Infrastructure/Persistencia/Configuraciones.cs).
    private const int Frutas = 1, Verduras = 2, Almacen = 3, Bebidas = 4, Mascotas = 5, Naturales = 6;

    private const UnidadMedida Kg = UnidadMedida.Kg;
    private const UnidadMedida Unidad = UnidadMedida.Unidad;

    public static IReadOnlyList<ProductoDePrueba> Productos { get; } =
    [
        // Frutas
        new("FRU-001", "Banana", Frutas, Kg, 89, 10),
        new("FRU-002", "Manzana roja", Frutas, Kg, 79, 8),
        new("FRU-003", "Naranja de jugo", Frutas, Kg, 45, 10),
        new("FRU-004", "Mandarina", Frutas, Kg, 59, 8),
        new("FRU-005", "Pera", Frutas, Kg, 85, 5),
        new("FRU-006", "Limón", Frutas, Kg, 69, 5),
        new("FRU-007", "Frutilla (bandeja 500 g)", Frutas, Unidad, 140, 5),

        // Verduras
        new("VER-001", "Tomate perita", Verduras, Kg, 89, 8),
        new("VER-002", "Papa", Verduras, Kg, 39, 20),
        new("VER-003", "Cebolla", Verduras, Kg, 45, 10),
        new("VER-004", "Zanahoria", Verduras, Kg, 45, 5),
        new("VER-005", "Zapallo kabutiá", Verduras, Kg, 49, 5),
        new("VER-006", "Boniato", Verduras, Kg, 55, 5),
        new("VER-007", "Morrón rojo", Verduras, Kg, 179, 3),
        new("VER-008", "Lechuga", Verduras, Unidad, 49, 6),

        // Almacén
        new("ALM-001", "Arroz 1 kg", Almacen, Unidad, 65, 6),
        new("ALM-002", "Fideos tallarín 500 g", Almacen, Unidad, 55, 6),
        new("ALM-003", "Aceite de girasol 900 ml", Almacen, Unidad, 119, 4),
        new("ALM-004", "Azúcar 1 kg", Almacen, Unidad, 59, 4),
        new("ALM-005", "Yerba mate 1 kg", Almacen, Unidad, 229, 4),
        new("ALM-006", "Huevos (docena)", Almacen, Unidad, 149, 5),

        // Bebidas
        new("BEB-001", "Agua sin gas 2 L", Bebidas, Unidad, 59, 6),
        new("BEB-002", "Agua con gas 2 L", Bebidas, Unidad, 59, 6),
        new("BEB-003", "Refresco cola 1,5 L", Bebidas, Unidad, 109, 6),
        new("BEB-004", "Jugo de naranja 1 L", Bebidas, Unidad, 89, 4),
        new("BEB-005", "Cerveza 1 L", Bebidas, Unidad, 149, 6),

        // Mascotas: raciones sueltas por kg o en bolsa por unidad
        new("MAS-001", "Ración perro adulto (suelta)", Mascotas, Kg, 119, 10),
        new("MAS-002", "Ración cachorro (suelta)", Mascotas, Kg, 149, 5),
        new("MAS-003", "Ración gato (suelta)", Mascotas, Kg, 159, 5),
        new("MAS-004", "Ración perro adulto bolsa 3 kg", Mascotas, Unidad, 449, 2),
        new("MAS-005", "Arena sanitaria 4 kg", Mascotas, Unidad, 219, 2),

        // Naturales: frutos secos, mantequilla de maní, miel
        new("NAT-001", "Nueces peladas", Naturales, Kg, 890, 1),
        new("NAT-002", "Almendras", Naturales, Kg, 1090, 1),
        new("NAT-003", "Maní tostado sin sal", Naturales, Kg, 349, 2),
        new("NAT-004", "Pasas de uva", Naturales, Kg, 399, 1),
        new("NAT-005", "Mantequilla de maní 350 g", Naturales, Unidad, 219, 3),
        new("NAT-006", "Miel 500 g", Naturales, Unidad, 249, 3),
    ];
}
