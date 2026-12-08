using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-01 Iniciar sesión. Verifica usuario y contraseña contra la base de RanchoVa!
/// y entrega un token de sesión (JWT) con el rol del usuario.
/// </summary>
public sealed class AutenticacionServicio(
    IUsuarioRepositorio usuarios,
    IHasherContrasenas hasher,
    IGeneradorToken generadorToken,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    // Flujo 2a: el mismo mensaje si el usuario no existe o si la contraseña es incorrecta,
    // para no revelar qué nombres de usuario existen (CP-16).
    public const string MensajeCredencialesInvalidas = "Usuario o contraseña incorrectos.";
    public const string MensajeUsuarioDesactivado = "Tu usuario está desactivado. Consultá al Administrador.";

    /// <summary>Flujo básico. Si la contraseña es temporal, no entrega token y pide elegir una nueva (flujo 2b).</summary>
    public async Task<ResultadoSesionDto> IniciarSesionAsync(IniciarSesionDto datos, CancellationToken ct)
    {
        var usuario = await ValidarCredencialesAsync(datos.NombreUsuario, datos.Contrasena, ct);

        if (usuario.DebeCambiarContrasena)
            return new ResultadoSesionDto(true, null, null, null); // CP-39

        return await EmitirSesionAsync(usuario, ct); // CP-15
    }

    /// <summary>Flujo 2b: primer ingreso o contraseña restablecida por el Administrador.</summary>
    public async Task<ResultadoSesionDto> EstablecerContrasenaAsync(NuevaContrasenaDto datos, CancellationToken ct)
    {
        var usuario = await ValidarCredencialesAsync(datos.NombreUsuario, datos.ContrasenaTemporal, ct);

        if (!usuario.DebeCambiarContrasena)
            throw new ReglaNegocioException("Tu contraseña ya fue elegida. Iniciá sesión con ella.");

        PoliticaContrasena.Validar(datos.ContrasenaNueva);
        if (datos.ContrasenaNueva == datos.ContrasenaTemporal)
            throw new ReglaNegocioException("La contraseña nueva tiene que ser distinta de la temporal.");

        usuario.EstablecerContrasena(hasher.Generar(datos.ContrasenaNueva));
        return await EmitirSesionAsync(usuario, ct);
    }

    /// <summary>Perfil del usuario de la sesión, para armar el menú según el rol.</summary>
    public async Task<PerfilDto> ObtenerPerfilAsync(int usuarioId, CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerAsync(usuarioId, ct);
        if (usuario is null || !usuario.Activo)
            throw new AccesoDenegadoException(MensajeUsuarioDesactivado);

        return APerfil(usuario);
    }

    private async Task<Usuario> ValidarCredencialesAsync(string? nombreUsuario, string? contrasena, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrEmpty(contrasena))
            throw new ReglaNegocioException("Completá el usuario y la contraseña."); // flujo 1a

        var usuario = await usuarios.ObtenerPorNombreUsuarioAsync(Usuario.NormalizarNombreUsuario(nombreUsuario), ct);

        // Se verifica aunque el usuario no exista, para que la respuesta tarde lo mismo en los dos casos.
        var contrasenaCorrecta = hasher.Verificar(contrasena, usuario?.ContrasenaHash);
        if (usuario is null || !contrasenaCorrecta)
            throw new CredencialesInvalidasException(MensajeCredencialesInvalidas); // CP-16

        // Recién con la contraseña correcta se informa que está desactivado (flujo 3a, CP-17).
        if (!usuario.Activo)
            throw new AccesoDenegadoException(MensajeUsuarioDesactivado);

        return usuario;
    }

    private async Task<ResultadoSesionDto> EmitirSesionAsync(Usuario usuario, CancellationToken ct)
    {
        usuario.RegistrarIngreso();
        await unidadDeTrabajo.GuardarAsync(ct);

        var token = generadorToken.Generar(usuario);
        return new ResultadoSesionDto(false, token.Token, token.ExpiraEn, APerfil(usuario));
    }

    private static PerfilDto APerfil(Usuario u) => new(u.NombreUsuario, u.NombreCompleto, u.Rol);
}
