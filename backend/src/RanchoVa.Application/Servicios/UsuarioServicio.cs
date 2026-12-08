using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-02 Gestionar usuarios y roles. Solo lo usa el Administrador (la API lo exige, CP-22).
/// Los usuarios no se borran: se desactivan, para conservar quién hizo cada operación (RN-11).
/// </summary>
public sealed class UsuarioServicio(
    IUsuarioRepositorio usuarios,
    IHasherContrasenas hasher,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    public const string MensajeUltimoAdministrador =
        "No se puede dejar el sistema sin un Administrador activo. Primero creá o activá otro Administrador.";

    public async Task<List<UsuarioDto>> ListarAsync(CancellationToken ct)
    {
        var lista = await usuarios.ListarAsync(ct);
        return lista.Select(ADto).ToList();
    }

    /// <summary>Flujo básico: alta con contraseña temporal, que el usuario cambia en su primer ingreso (CP-19).</summary>
    public async Task<UsuarioDto> CrearAsync(CrearUsuarioDto datos, CancellationToken ct)
    {
        ValidarRol(datos.Rol);
        PoliticaContrasena.Validar(datos.ContrasenaTemporal);

        // El constructor valida y normaliza el nombre de usuario ("NRepetto " y "nrepetto" son el mismo).
        var usuario = new Usuario(datos.NombreUsuario, datos.NombreCompleto, datos.Rol, hasher.Generar(datos.ContrasenaTemporal));

        if (await usuarios.ObtenerPorNombreUsuarioAsync(usuario.NombreUsuario, ct) is not null)
            throw new ConflictoException($"Ya existe el usuario «{usuario.NombreUsuario}»."); // flujo 2a, CP-20

        usuarios.Agregar(usuario);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(usuario);
    }

    /// <summary>Flujo 1a: editar el nombre y el rol. No se puede quitar el rol al último Administrador (flujo 1b, CP-21).</summary>
    public async Task<UsuarioDto> ActualizarAsync(int id, ActualizarUsuarioDto datos, int usuarioSesionId, CancellationToken ct)
    {
        ValidarRol(datos.Rol);
        var usuario = await ObtenerParaModificarAsync(id, ct);

        if (usuario.Rol != datos.Rol)
        {
            if (usuario.Id == usuarioSesionId)
                throw new ReglaNegocioException("No podés cambiar tu propio rol. Pedile a otro Administrador que lo haga.");

            if (usuario.Rol == Rol.Administrador && usuario.Activo)
                await ExigirOtroAdministradorActivoAsync(ct);

            usuario.CambiarRol(datos.Rol);
        }

        usuario.CambiarNombreCompleto(datos.NombreCompleto);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(usuario);
    }

    /// <summary>Flujo 1a: desactivar o volver a activar. No se puede desactivar al último Administrador (flujo 1b, CP-10).</summary>
    public async Task<UsuarioDto> CambiarEstadoAsync(int id, bool activo, int usuarioSesionId, CancellationToken ct)
    {
        var usuario = await ObtenerParaModificarAsync(id, ct);

        if (activo)
        {
            usuario.Activar();
        }
        else if (usuario.Activo)
        {
            if (usuario.Id == usuarioSesionId)
                throw new ReglaNegocioException("No podés desactivar tu propio usuario.");

            if (usuario.Rol == Rol.Administrador)
                await ExigirOtroAdministradorActivoAsync(ct);

            // Al desactivarlo pierde el acceso en su próxima llamada a la API, aunque su sesión no haya vencido.
            usuario.Desactivar();
        }

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(usuario);
    }

    /// <summary>
    /// Flujo 1a: el Administrador asigna una contraseña temporal nueva, por ejemplo si el usuario olvidó la suya.
    /// En el próximo ingreso el sistema le pide elegir una definitiva (CU-01, flujo 2b).
    /// </summary>
    public async Task<UsuarioDto> RestablecerContrasenaAsync(int id, RestablecerContrasenaDto datos, CancellationToken ct)
    {
        PoliticaContrasena.Validar(datos.ContrasenaTemporal);
        var usuario = await ObtenerParaModificarAsync(id, ct);

        usuario.RestablecerContrasena(hasher.Generar(datos.ContrasenaTemporal));
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(usuario);
    }

    // RN-11: el usuario que se modifica es Administrador activo; tiene que quedar al menos otro.
    private async Task ExigirOtroAdministradorActivoAsync(CancellationToken ct)
    {
        if (await usuarios.ContarAdministradoresActivosAsync(ct) <= 1)
            throw new ReglaNegocioException(MensajeUltimoAdministrador);
    }

    private static void ValidarRol(Rol rol)
    {
        if (!Enum.IsDefined(rol))
            throw new ReglaNegocioException("Elegí un rol válido: Administrador o Cajero.");
    }

    private async Task<Usuario> ObtenerParaModificarAsync(int id, CancellationToken ct)
        => await usuarios.ObtenerParaModificarAsync(id, ct) ?? throw new NoEncontradoException($"No existe el usuario {id}.");

    // Nunca se devuelve el hash de la contraseña.
    private static UsuarioDto ADto(Usuario u) => new(
        u.Id, u.NombreUsuario, u.NombreCompleto, u.Rol, u.Activo, u.DebeCambiarContrasena, u.FechaAlta, u.UltimoIngreso);
}
