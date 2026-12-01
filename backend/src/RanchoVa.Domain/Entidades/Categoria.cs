using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Categoría del catálogo: Frutas, Verduras, Almacén, Bebidas, Mascotas, Naturales…
/// </summary>
public class Categoria
{
    public const int LargoMaximoNombre = 50;

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public bool Activa { get; private set; } = true;

    private Categoria() { } // Requerido por EF Core

    public Categoria(string nombre)
    {
        CambiarNombre(nombre);
    }

    public void CambiarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaNegocioException("El nombre de la categoría es obligatorio.");

        var limpio = nombre.Trim();
        if (limpio.Length > LargoMaximoNombre)
            throw new ReglaNegocioException($"El nombre de la categoría admite hasta {LargoMaximoNombre} caracteres.");

        Nombre = limpio;
    }

    public void Desactivar() => Activa = false;

    public void Activar() => Activa = true;
}
