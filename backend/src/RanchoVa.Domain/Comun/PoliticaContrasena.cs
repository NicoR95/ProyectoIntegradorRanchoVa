namespace RanchoVa.Domain.Comun;

/// <summary>
/// Política de contraseñas de RanchoVa! (RNF-01): al menos 8 caracteres y un número.
/// La pantalla «Elegí tu contraseña» muestra las mismas reglas (frontend/src/config.js).
/// </summary>
public static class PoliticaContrasena
{
    public const int LargoMinimo = 8;
    public const int LargoMaximo = 128;
    public const string Descripcion = "La contraseña debe tener al menos 8 caracteres e incluir un número.";

    public static bool Cumple(string? contrasena) =>
        !string.IsNullOrEmpty(contrasena)
        && contrasena.Length >= LargoMinimo
        && contrasena.Length <= LargoMaximo
        && contrasena.Any(char.IsDigit);

    public static void Validar(string? contrasena)
    {
        if (!Cumple(contrasena))
            throw new ReglaNegocioException(Descripcion);
    }
}
