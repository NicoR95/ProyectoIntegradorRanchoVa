using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Ficha del usuario en RanchoVa!. La contraseña no se guarda: la gestiona Amazon Cognito.
/// El usuario se identifica por el "sub" que Cognito incluye en el token.
/// </summary>
public class Usuario
{
    public int Id { get; private set; }
    public string CognitoSub { get; private set; } = string.Empty;
    public string NombreUsuario { get; private set; } = string.Empty;
    public string NombreCompleto { get; private set; } = string.Empty;
    public Rol Rol { get; private set; }
    public bool Activo { get; private set; } = true;
    public DateTime FechaAlta { get; private set; }

    private Usuario() { } // Requerido por EF Core

    public Usuario(string cognitoSub, string nombreUsuario, string nombreCompleto, Rol rol)
    {
        if (string.IsNullOrWhiteSpace(cognitoSub))
            throw new ReglaNegocioException("Falta el identificador de Cognito del usuario.");
        if (string.IsNullOrWhiteSpace(nombreUsuario))
            throw new ReglaNegocioException("El nombre de usuario es obligatorio.");
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            throw new ReglaNegocioException("El nombre completo es obligatorio.");

        CognitoSub = cognitoSub.Trim();
        NombreUsuario = nombreUsuario.Trim().ToLowerInvariant();
        NombreCompleto = nombreCompleto.Trim();
        Rol = rol;
        FechaAlta = DateTime.UtcNow;
    }

    // RN-11 (no dejar el sistema sin Administrador activo) se controla en el servicio de usuarios (CU-02, Sprint 4).
    public void Desactivar() => Activo = false;

    public void Activar() => Activo = true;

    public void CambiarRol(Rol rol) => Rol = rol;
}
