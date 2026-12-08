using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Domain;

namespace RanchoVa.Api.Autenticacion;

/// <summary>Sección «Jwt» de la configuración. La clave NO va en appsettings: se guarda con dotnet user-secrets.</summary>
public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";

    public string Emisor { get; set; } = "RanchoVa.Api";
    public string Audiencia { get; set; } = "RanchoVa.Web";
    public string Clave { get; set; } = string.Empty;

    /// <summary>Duración de la sesión. 480 minutos = un turno de 8 horas (CP-18: al vencer, pide iniciar sesión de nuevo).</summary>
    public int DuracionMinutos { get; set; } = 480;

    public SymmetricSecurityKey CrearClaveDeFirma() => new(Encoding.UTF8.GetBytes(Clave));
}

/// <summary>Nombres de los datos (claims) que lleva el token.</summary>
public static class Reclamos
{
    public const string UsuarioId = "sub";
    public const string NombreUsuario = "usuario";
    public const string Rol = "rol";
}

/// <summary>Políticas de autorización. El Administrador hereda los permisos del Cajero.</summary>
public static class Politicas
{
    public const string Cajero = "Cajero";
    public const string Administrador = "Administrador";
}

public static class AutenticacionJwt
{
    /// <summary>
    /// CU-01 y RNF-01: la API emite su propio token (JWT firmado con HMAC-SHA256) y lo valida en cada llamada:
    /// firma, emisor, destinatario y vigencia. Además comprueba que el usuario siga activo en la base (RN-11).
    /// </summary>
    public static IServiceCollection AddAutenticacionJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpcionesJwt>()
            .Bind(configuration.GetSection(OpcionesJwt.Seccion))
            .Validate(o => Encoding.UTF8.GetByteCount(o.Clave) >= 32,
                "Falta la clave para firmar los tokens (Jwt:Clave) o tiene menos de 32 caracteres. " +
                "Configurala con dotnet user-secrets como indica el README (paso 2).")
            .Validate(o => o.DuracionMinutos > 0, "Jwt:DuracionMinutos tiene que ser mayor que cero.")
            .ValidateOnStart();

        services.AddSingleton<IGeneradorToken, GeneradorTokenJwt>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Se configura en diferido para leer la clave ya validada.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesJwt>>((o, opciones) =>
            {
                var jwt = opciones.Value;
                o.MapInboundClaims = false; // conserva los nombres "sub", "usuario" y "rol"
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Emisor,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audiencia,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CrearClaveDeFirma(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = Reclamos.NombreUsuario,
                    RoleClaimType = Reclamos.Rol
                };
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async contexto =>
                    {
                        var id = contexto.Principal?.FindFirst(Reclamos.UsuarioId)?.Value;
                        var usuarios = contexto.HttpContext.RequestServices.GetRequiredService<IUsuarioRepositorio>();

                        // Un usuario desactivado pierde el acceso aunque su token no haya vencido (CU-01, flujo 3a).
                        if (!int.TryParse(id, out var usuarioId) ||
                            !await usuarios.EstaActivoAsync(usuarioId, contexto.HttpContext.RequestAborted))
                        {
                            contexto.Fail("Usuario inexistente o desactivado.");
                        }
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Politicas.Cajero, p => p.RequireRole(nameof(Rol.Cajero), nameof(Rol.Administrador)))
            .AddPolicy(Politicas.Administrador, p => p.RequireRole(nameof(Rol.Administrador)));

        return services;
    }

    /// <summary>Id del usuario de la sesión (dato "sub" del token).</summary>
    public static int UsuarioId(this System.Security.Claims.ClaimsPrincipal usuario) =>
        int.Parse(usuario.FindFirst(Reclamos.UsuarioId)!.Value);
}
