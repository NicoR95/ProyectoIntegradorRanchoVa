using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Usuario de RanchoVa! (CU-01, CU-02). La contraseña nunca se guarda: solo su hash
/// (PBKDF2 con sal aleatoria), que no permite recuperar la contraseña original (RNF-01).
/// </summary>
public class Usuario
{
    public const int LargoMaximoNombreUsuario = 50;
    public const int LargoMaximoNombreCompleto = 100;

    public int Id { get; private set; }
    public string NombreUsuario { get; private set; } = string.Empty;
    public string NombreCompleto { get; private set; } = string.Empty;
    public string ContrasenaHash { get; private set; } = string.Empty;

    /// <summary>Contraseña temporal asignada por el Administrador: debe cambiarse en el próximo ingreso (CU-01, flujo 2b).</summary>
    public bool DebeCambiarContrasena { get; private set; }

    public Rol Rol { get; private set; }
    public bool Activo { get; private set; } = true;
    public DateTime FechaAlta { get; private set; }
    public DateTime? UltimoIngreso { get; private set; }

    private Usuario() { } // Requerido por EF Core

    /// <summary>Alta de un usuario con contraseña temporal (la elige el Administrador).</summary>
    public Usuario(string nombreUsuario, string nombreCompleto, Rol rol, string hashContrasenaTemporal)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario))
            throw new ReglaNegocioException("El nombre de usuario es obligatorio.");
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            throw new ReglaNegocioException("El nombre completo es obligatorio.");
        if (string.IsNullOrWhiteSpace(hashContrasenaTemporal))
            throw new ReglaNegocioException("Falta la contraseña temporal del usuario.");

        var normalizado = NormalizarNombreUsuario(nombreUsuario);
        if (normalizado.Length > LargoMaximoNombreUsuario || normalizado.Any(char.IsWhiteSpace))
            throw new ReglaNegocioException($"El nombre de usuario no puede tener espacios ni más de {LargoMaximoNombreUsuario} caracteres.");

        NombreUsuario = normalizado;
        NombreCompleto = ValidarNombreCompleto(nombreCompleto);
        Rol = rol;
        ContrasenaHash = hashContrasenaTemporal;
        DebeCambiarContrasena = true;
        FechaAlta = DateTime.UtcNow;
    }

    /// <summary>El Administrador corrige el nombre que se muestra en pantalla (CU-02, flujo 1a).</summary>
    public void CambiarNombreCompleto(string nombreCompleto) => NombreCompleto = ValidarNombreCompleto(nombreCompleto);

    private static string ValidarNombreCompleto(string nombreCompleto)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            throw new ReglaNegocioException("El nombre completo es obligatorio.");

        var nombre = nombreCompleto.Trim();
        if (nombre.Length > LargoMaximoNombreCompleto)
            throw new ReglaNegocioException($"El nombre completo no puede superar los {LargoMaximoNombreCompleto} caracteres.");
        return nombre;
    }

    /// <summary>"NRepetto " y "nrepetto" son el mismo usuario.</summary>
    public static string NormalizarNombreUsuario(string nombreUsuario) => nombreUsuario.Trim().ToLowerInvariant();

    /// <summary>El usuario eligió su contraseña definitiva (CU-01, flujo 2b).</summary>
    public void EstablecerContrasena(string nuevoHash)
    {
        if (string.IsNullOrWhiteSpace(nuevoHash))
            throw new ReglaNegocioException("Falta la contraseña nueva.");
        ContrasenaHash = nuevoHash;
        DebeCambiarContrasena = false;
    }

    /// <summary>El Administrador asigna una contraseña temporal nueva (CU-02, flujo 1a).</summary>
    public void RestablecerContrasena(string hashTemporal)
    {
        if (string.IsNullOrWhiteSpace(hashTemporal))
            throw new ReglaNegocioException("Falta la contraseña temporal.");
        ContrasenaHash = hashTemporal;
        DebeCambiarContrasena = true;
    }

    public void RegistrarIngreso() => UltimoIngreso = DateTime.UtcNow;

    // RN-11 (no dejar el sistema sin Administrador activo) se controla en UsuarioServicio (CU-02),
    // porque necesita saber cuántos Administradores activos hay en la base.
    public void Desactivar() => Activo = false;

    public void Activar() => Activo = true;

    public void CambiarRol(Rol rol) => Rol = rol;
}
