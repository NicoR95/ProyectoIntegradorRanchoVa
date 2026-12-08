using System.Security.Cryptography;
using RanchoVa.Application.Seguridad;

namespace RanchoVa.Infrastructure.Seguridad;

/// <summary>
/// Hash de contraseñas con PBKDF2-HMAC-SHA256, sal aleatoria de 16 bytes y 600.000 iteraciones
/// (valor recomendado por OWASP). Solo usa la biblioteca estándar de .NET.
/// Formato guardado: PBKDF2-SHA256$iteraciones$sal(base64)$hash(base64).
/// </summary>
public sealed class HasherContrasenasPbkdf2 : IHasherContrasenas
{
    private const string Algoritmo = "PBKDF2-SHA256";
    private const int Iteraciones = 600_000;
    private const int LargoSal = 16;
    private const int LargoHash = 32;
    private static readonly byte[] SalFicticia = new byte[LargoSal];

    public string Generar(string contrasena)
    {
        var sal = RandomNumberGenerator.GetBytes(LargoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, Iteraciones, HashAlgorithmName.SHA256, LargoHash);
        return $"{Algoritmo}${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string contrasena, string? hashGuardado)
    {
        if (hashGuardado is null)
        {
            // Usuario inexistente: se hace el mismo trabajo para no revelarlo por el tiempo de respuesta.
            Rfc2898DeriveBytes.Pbkdf2(contrasena, SalFicticia, Iteraciones, HashAlgorithmName.SHA256, LargoHash);
            return false;
        }

        var partes = hashGuardado.Split('$');
        if (partes.Length != 4 || partes[0] != Algoritmo || !int.TryParse(partes[1], out var iteraciones) || iteraciones <= 0)
            return false;

        byte[] sal, esperado;
        try
        {
            sal = Convert.FromBase64String(partes[2]);
            esperado = Convert.FromBase64String(partes[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (sal.Length == 0 || esperado.Length == 0)
            return false;

        var calculado = Rfc2898DeriveBytes.Pbkdf2(contrasena, sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);

        // Comparación en tiempo constante: no corta en el primer byte distinto.
        return CryptographicOperations.FixedTimeEquals(calculado, esperado);
    }
}
