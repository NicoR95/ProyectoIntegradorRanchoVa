using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;

namespace RanchoVa.Api.Autenticacion;

public sealed class OpcionesCognito
{
    public string Region { get; set; } = string.Empty;
    public string UserPoolId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
}

/// <summary>Políticas de autorización. El Administrador hereda los permisos del Cajero.</summary>
public static class Politicas
{
    public const string Cajero = "Cajero";
    public const string Administrador = "Administrador";
}

public static class AutenticacionCognito
{
    /// <summary>
    /// CU-01: la API valida el token de acceso emitido por Amazon Cognito (firma, emisor, vigencia y cliente)
    /// y toma el rol del grupo de Cognito (claim "cognito:groups"). Además comprueba que el usuario
    /// exista y esté activo en la base de RanchoVa! (RN-11).
    /// </summary>
    public static IServiceCollection AddAutenticacionCognito(this IServiceCollection services, IConfiguration configuration)
    {
        var opciones = configuration.GetSection("Cognito").Get<OpcionesCognito>()
            ?? throw new InvalidOperationException("Falta la sección «Cognito» en appsettings.");

        var emisor = $"https://cognito-idp.{opciones.Region}.amazonaws.com/{opciones.UserPoolId}";

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.Authority = emisor; // descarga las claves públicas (JWKS) del grupo de usuarios
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = emisor,
                    // El token de acceso de Cognito no trae "aud": el cliente se valida con "client_id" más abajo.
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    RoleClaimType = "cognito:groups",
                    NameClaimType = "username"
                };
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async contexto =>
                    {
                        var principal = contexto.Principal!;

                        if (principal.FindFirst("token_use")?.Value != "access" ||
                            principal.FindFirst("client_id")?.Value != opciones.ClientId)
                        {
                            contexto.Fail("El token no corresponde a RanchoVa!.");
                            return;
                        }

                        var sub = principal.FindFirst("sub")?.Value;
                        var usuarios = contexto.HttpContext.RequestServices.GetRequiredService<IUsuarioRepositorio>();
                        var usuario = sub is null
                            ? null
                            : await usuarios.ObtenerPorCognitoSubAsync(sub, contexto.HttpContext.RequestAborted);

                        if (usuario is null || !usuario.Activo)
                            contexto.Fail("Usuario no registrado o desactivado."); // CU-01, flujo 3a
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Politicas.Cajero, p => p.RequireRole(nameof(Rol.Cajero), nameof(Rol.Administrador)))
            .AddPolicy(Politicas.Administrador, p => p.RequireRole(nameof(Rol.Administrador)));

        return services;
    }
}
