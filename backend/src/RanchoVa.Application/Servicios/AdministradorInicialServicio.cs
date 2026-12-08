using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// Crea el primer Administrador cuando la base está vacía. Los demás usuarios
/// los da de alta el Administrador desde la pantalla Usuarios (CU-02).
/// </summary>
public sealed class AdministradorInicialServicio(
    IUsuarioRepositorio usuarios,
    IHasherContrasenas hasher,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    /// <summary>
    /// Si no hay usuarios, crea el Administrador con una contraseña temporal y la devuelve
    /// (en el primer ingreso el sistema obliga a cambiarla). Si ya hay usuarios, devuelve null.
    /// </summary>
    public async Task<string?> CrearSiNoHayUsuariosAsync(string nombreUsuario, string nombreCompleto, CancellationToken ct)
    {
        if (await usuarios.HayUsuariosAsync(ct))
            return null;

        var temporal = GeneradorContrasenaTemporal.Generar();
        usuarios.Agregar(new Usuario(nombreUsuario, nombreCompleto, Rol.Administrador, hasher.Generar(temporal)));
        await unidadDeTrabajo.GuardarAsync(ct);
        return temporal;
    }
}
