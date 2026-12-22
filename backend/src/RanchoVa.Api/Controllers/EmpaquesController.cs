using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-24 Gestionar empaques y rangos de peso (solo Administrador). El Cajero solo los consulta: los necesita al recibir mercadería (CU-05).</summary>
[ApiController]
[Route("api/empaques")]
[Authorize(Policy = Politicas.Cajero)]
public class EmpaquesController(EmpaqueServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<List<TipoEmpaqueDto>> ListarTipos([FromQuery] bool incluirInactivos, CancellationToken ct) =>
        servicio.ListarTiposAsync(incluirInactivos, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPost]
    public async Task<ActionResult<TipoEmpaqueDto>> CrearTipo(GuardarTipoEmpaqueDto datos, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await servicio.CrearTipoAsync(datos, ct));

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPut("{id:int}")]
    public Task<TipoEmpaqueDto> ActualizarTipo(int id, GuardarTipoEmpaqueDto datos, CancellationToken ct) =>
        servicio.ActualizarTipoAsync(id, datos, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPost("{id:int}/desactivar")]
    public Task<TipoEmpaqueDto> Desactivar(int id, CancellationToken ct) => servicio.CambiarEstadoTipoAsync(id, false, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPost("{id:int}/activar")]
    public Task<TipoEmpaqueDto> Activar(int id, CancellationToken ct) => servicio.CambiarEstadoTipoAsync(id, true, ct);

    // ---------- Rangos de peso (RN-15) ----------

    [HttpGet("rangos")]
    public Task<List<RangoEmpaqueDto>> ListarRangos([FromQuery] int? productoId, CancellationToken ct) =>
        servicio.ListarRangosAsync(productoId, ct);

    /// <summary>Crea el rango o actualiza el existente para ese producto y empaque.</summary>
    [Authorize(Policy = Politicas.Administrador)]
    [HttpPut("rangos")]
    public Task<RangoEmpaqueDto> GuardarRango(GuardarRangoEmpaqueDto datos, CancellationToken ct) =>
        servicio.GuardarRangoAsync(datos, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpDelete("rangos/{id:int}")]
    public async Task<IActionResult> EliminarRango(int id, CancellationToken ct)
    {
        await servicio.EliminarRangoAsync(id, ct);
        return NoContent();
    }
}
