using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RanchoVa.Application.Seguridad;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Api.Autenticacion;

/// <summary>
/// Emite el token de sesión: un JWT firmado con HMAC-SHA256 que contiene el id, el nombre de usuario
/// y el rol. No lleva la contraseña ni datos sensibles.
/// </summary>
public sealed class GeneradorTokenJwt(IOptions<OpcionesJwt> opciones) : IGeneradorToken
{
    private readonly JsonWebTokenHandler _manejador = new();

    public TokenEmitido Generar(Usuario usuario)
    {
        var jwt = opciones.Value;
        var ahora = DateTime.UtcNow;
        var expira = ahora.AddMinutes(jwt.DuracionMinutos);

        var token = _manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Emisor,
            Audience = jwt.Audiencia,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            SigningCredentials = new SigningCredentials(jwt.CrearClaveDeFirma(), SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                [Reclamos.UsuarioId] = usuario.Id.ToString(),
                [Reclamos.NombreUsuario] = usuario.NombreUsuario,
                [Reclamos.Rol] = usuario.Rol.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
            }
        });

        return new TokenEmitido(token, expira);
    }
}
