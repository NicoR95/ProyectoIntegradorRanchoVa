using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// CU-02 Gestionar usuarios y roles. Todo el controlador exige el rol Administrador:
/// si un Cajero llama a la API, recibe 403 aunque fuerce la URL (CP-22, RNF-01).
/// </summary>
[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = Politicas.Administrador)]
public class UsuariosController(UsuarioServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<List<UsuarioDto>> Listar(CancellationToken ct) => servicio.ListarAsync(ct);

    [HttpPost]
    public async Task<ActionResult<UsuarioDto>> Crear(CrearUsuarioDto datos, CancellationToken ct)
    {
        var creado = await servicio.CrearAsync(datos, ct);
        return StatusCode(StatusCodes.Status201Created, creado);
    }

    [HttpPut("{id:int}")]
    public Task<UsuarioDto> Actualizar(int id, ActualizarUsuarioDto datos, CancellationToken ct) =>
        servicio.ActualizarAsync(id, datos, User.UsuarioId(), ct);

    [HttpPost("{id:int}/desactivar")]
    public Task<UsuarioDto> Desactivar(int id, CancellationToken ct) =>
        servicio.CambiarEstadoAsync(id, false, User.UsuarioId(), ct);

    [HttpPost("{id:int}/activar")]
    public Task<UsuarioDto> Activar(int id, CancellationToken ct) =>
        servicio.CambiarEstadoAsync(id, true, User.UsuarioId(), ct);

    [HttpPost("{id:int}/restablecer-contrasena")]
    public Task<UsuarioDto> RestablecerContrasena(int id, RestablecerContrasenaDto datos, CancellationToken ct) =>
        servicio.RestablecerContrasenaAsync(id, datos, ct);
}
