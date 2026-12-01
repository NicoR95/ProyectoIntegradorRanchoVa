using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;

namespace RanchoVa.Application.Servicios;

/// <summary>CU-01: devuelve el perfil del usuario que inició sesión con Amazon Cognito.</summary>
public sealed class SesionServicio(IUsuarioRepositorio usuarios)
{
    public async Task<PerfilDto> ObtenerPerfilAsync(string cognitoSub, CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerPorCognitoSubAsync(cognitoSub, ct)
            ?? throw new NoEncontradoException("El usuario no está registrado en RanchoVa!.");

        return new PerfilDto(usuario.NombreUsuario, usuario.NombreCompleto, usuario.Rol);
    }
}
