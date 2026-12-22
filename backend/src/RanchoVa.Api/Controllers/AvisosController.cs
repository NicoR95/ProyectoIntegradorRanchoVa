using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// RF-16 Canal interno. Todos ven los avisos y marcan las tareas; publicar, fijar y archivar es del Administrador.
/// </summary>
[ApiController]
[Route("api/avisos")]
[Authorize(Policy = Politicas.Cajero)]
public class AvisosController(AvisoServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<List<AvisoDto>> Listar(CancellationToken ct) => servicio.ListarAsync(ct);

    [HttpPost]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<AvisoDto>> Crear(CrearAvisoDto datos, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await servicio.CrearAsync(datos, User.UsuarioId(), ct));

    [HttpPost("{id:int}/completar")]
    public Task<AvisoDto> Completar(int id, CancellationToken ct) => servicio.CompletarAsync(id, User.UsuarioId(), ct);

    [HttpPost("{id:int}/reabrir")]
    public Task<AvisoDto> Reabrir(int id, CancellationToken ct) => servicio.ReabrirAsync(id, ct);

    [HttpPost("{id:int}/fijar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<AvisoDto> Fijar(int id, [FromQuery] bool valor, CancellationToken ct) => servicio.FijarAsync(id, valor, ct);

    [HttpPost("{id:int}/archivar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<AvisoDto> Archivar(int id, CancellationToken ct) => servicio.ArchivarAsync(id, ct);
}
