using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-04 Gestionar proveedores. Solo el Administrador (RF-03, aplicado en el servidor). El Cajero solo los consulta: los necesita al recibir mercadería (CU-05).</summary>
[ApiController]
[Route("api/proveedores")]
[Authorize(Policy = Politicas.Cajero)]
public class ProveedoresController(ProveedorServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<List<ProveedorDto>> Listar([FromQuery] string? texto, [FromQuery] bool incluirInactivos, CancellationToken ct) =>
        servicio.ListarAsync(texto, incluirInactivos, ct);

    [HttpGet("{id:int}")]
    public Task<ProveedorDto> Obtener(int id, CancellationToken ct) => servicio.ObtenerAsync(id, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPost]
    public async Task<ActionResult<ProveedorDto>> Crear(GuardarProveedorDto datos, CancellationToken ct)
    {
        var creado = await servicio.CrearAsync(datos, ct);
        return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
    }

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPut("{id:int}")]
    public Task<ProveedorDto> Actualizar(int id, GuardarProveedorDto datos, CancellationToken ct) =>
        servicio.ActualizarAsync(id, datos, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPost("{id:int}/desactivar")]
    public Task<ProveedorDto> Desactivar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, false, ct);

    [Authorize(Policy = Politicas.Administrador)]
    [HttpPost("{id:int}/activar")]
    public Task<ProveedorDto> Activar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, true, ct);
}
