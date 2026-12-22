using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// CU-05 Registrar ingreso de mercadería. El Cajero registra lo que recibe sin costos ni factura y nunca
/// los ve; el Administrador registra ingresos completos y completa los pendientes (RN-21). La regla se
/// aplica en el servidor (RNF-01).
/// </summary>
[ApiController]
[Route("api/ingresos")]
[Authorize(Policy = Politicas.Cajero)]
public class IngresosController(IngresoMercaderiaServicio servicio) : ControllerBase
{
    private bool EsAdministrador => User.IsInRole(Politicas.Administrador);

    [HttpGet]
    public Task<List<IngresoDto>> Listar([FromQuery] int? proveedorId, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, CancellationToken ct) =>
        servicio.ListarAsync(proveedorId, desde, hasta, EsAdministrador, ct);

    [HttpGet("{id:int}")]
    public Task<IngresoDto> Obtener(int id, CancellationToken ct) => servicio.ObtenerAsync(id, EsAdministrador, ct);

    [HttpPost]
    public async Task<ActionResult<IngresoDto>> Registrar(CrearIngresoDto datos, CancellationToken ct)
    {
        var ingreso = await servicio.RegistrarAsync(datos, User.UsuarioId(), EsAdministrador, ct);
        return CreatedAtAction(nameof(Obtener), new { id = ingreso.Id }, ingreso);
    }

    [HttpPost("{id:int}/costos")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<IngresoDto> CompletarCostos(int id, CompletarCostosIngresoDto datos, CancellationToken ct) =>
        servicio.CompletarCostosAsync(id, datos, ct);

    [HttpPost("{id:int}/factura/{facturaId:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<IngresoDto> AsociarFactura(int id, int facturaId, CancellationToken ct) =>
        servicio.AsociarFacturaAsync(id, facturaId, ct);

    [HttpPost("{id:int}/sin-factura")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<IngresoDto> MarcarSinFactura(int id, CancellationToken ct) => servicio.MarcarSinFacturaAsync(id, ct);
}
