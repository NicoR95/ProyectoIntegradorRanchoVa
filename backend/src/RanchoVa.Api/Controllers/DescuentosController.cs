using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-26 Gestionar descuentos: promociones, cupones y convenios (solo Administrador; los convenios también los ve el Cajero).</summary>
[ApiController]
[Route("api/descuentos")]
[Authorize(Policy = Politicas.Cajero)]
public class DescuentosController(DescuentoServicio servicio) : ControllerBase
{
    /// <summary>El Cajero solo puede consultar los convenios (para asignarlos al dar de alta un cliente).</summary>
    [HttpGet]
    public async Task<ActionResult<List<DescuentoDto>>> Listar([FromQuery] TipoDescuento? tipo, CancellationToken ct)
    {
        if (!User.IsInRole(Politicas.Administrador) && tipo != TipoDescuento.Convenio)
            return Forbid();
        return await servicio.ListarAsync(tipo, ct);
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<DescuentoDto>> Crear(GuardarDescuentoDto datos, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await servicio.CrearAsync(datos, ct));

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<DescuentoDto> Actualizar(int id, GuardarDescuentoDto datos, CancellationToken ct) => servicio.ActualizarAsync(id, datos, ct);

    [HttpPost("{id:int}/desactivar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<DescuentoDto> Desactivar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, false, ct);

    [HttpPost("{id:int}/activar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<DescuentoDto> Activar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, true, ct);
}
