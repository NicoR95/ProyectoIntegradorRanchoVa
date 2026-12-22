using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-16 y CU-17: reportes del Administrador (RF-12). La autorización se aplica en el servidor (RNF-01).</summary>
[ApiController]
[Route("api/reportes")]
[Authorize(Policy = Politicas.Administrador)]
public class ReportesController(ReporteServicio servicio) : ControllerBase
{
    /// <summary>CU-17: existencias valorizadas, faltantes y movimientos del período.</summary>
    [HttpGet("stock")]
    public Task<ReporteStockDto> Stock([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] int? categoriaId,
        [FromQuery] bool incluirInactivos, CancellationToken ct) =>
        servicio.StockAsync(desde, hasta, categoriaId, incluirInactivos, ct);
}
