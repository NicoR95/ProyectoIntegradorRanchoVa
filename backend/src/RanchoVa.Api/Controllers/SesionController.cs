using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-01: al abrir la aplicación con una sesión guardada, el front-end pide el perfil para armar el menú del rol.</summary>
[ApiController]
[Route("api/sesion")]
[Authorize(Policy = Politicas.Cajero)]
public class SesionController(AutenticacionServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<PerfilDto> Obtener(CancellationToken ct) => servicio.ObtenerPerfilAsync(User.UsuarioId(), ct);
}
