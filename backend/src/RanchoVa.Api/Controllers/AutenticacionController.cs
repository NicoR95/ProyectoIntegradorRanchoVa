using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// CU-01 Iniciar sesión. Son las únicas operaciones que se pueden llamar sin token.
/// Tienen un límite de intentos por minuto para frenar ataques de fuerza bruta.
/// </summary>
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting(LimiteIntentos.Politica)]
public class AutenticacionController(AutenticacionServicio servicio) : ControllerBase
{
    /// <summary>Usuario y contraseña. Responde 401 si no son correctos y 403 si el usuario está desactivado.</summary>
    [HttpPost("login")]
    public Task<ResultadoSesionDto> IniciarSesion(IniciarSesionDto datos, CancellationToken ct) =>
        servicio.IniciarSesionAsync(datos, ct);

    /// <summary>Primer ingreso: reemplaza la contraseña temporal y entrega el token.</summary>
    [HttpPost("nueva-contrasena")]
    public Task<ResultadoSesionDto> NuevaContrasena(NuevaContrasenaDto datos, CancellationToken ct) =>
        servicio.EstablecerContrasenaAsync(datos, ct);
}

public static class LimiteIntentos
{
    public const string Politica = "intentos-de-ingreso";
    public const int IntentosPorMinuto = 10;
}
