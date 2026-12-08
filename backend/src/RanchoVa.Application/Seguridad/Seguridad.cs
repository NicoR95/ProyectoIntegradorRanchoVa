using System.Security.Cryptography;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Seguridad;

/// <summary>
/// Convierte una contraseña en un hash irreversible y lo verifica (RNF-01).
/// La implementación (PBKDF2) está en la capa de infraestructura.
/// </summary>
public interface IHasherContrasenas
{
    string Generar(string contrasena);

    /// <summary>
    /// Devuelve true si la contraseña corresponde al hash guardado. Si <paramref name="hashGuardado"/> es null
    /// (el usuario no existe), igual hace el cálculo y devuelve false: así la respuesta tarda lo mismo
    /// y no revela qué usuarios existen.
    /// </summary>
    bool Verificar(string contrasena, string? hashGuardado);
}

/// <summary>Emite el token de sesión (JWT) que el front-end envía en cada llamada a la API.</summary>
public interface IGeneradorToken
{
    TokenEmitido Generar(Usuario usuario);
}

public sealed record TokenEmitido(string Token, DateTime ExpiraEn);

/// <summary>Contraseñas temporales que cumplen la política: 10 caracteres con letras y números.</summary>
public static class GeneradorContrasenaTemporal
{
    // Sin caracteres que se confunden al dictarlos o leerlos (0/O, 1/l/I).
    private const string Letras = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Numeros = "23456789";

    public static string Generar()
    {
        var caracteres = new char[10];
        for (var i = 0; i < 6; i++)
            caracteres[i] = Letras[RandomNumberGenerator.GetInt32(Letras.Length)];
        for (var i = 6; i < caracteres.Length; i++)
            caracteres[i] = Numeros[RandomNumberGenerator.GetInt32(Numeros.Length)];

        RandomNumberGenerator.Shuffle(caracteres.AsSpan());
        return new string(caracteres);
    }
}
