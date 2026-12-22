using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// CU-06 Registrar merma (Cajero y Administrador), CU-18 Registrar ajuste de inventario y
/// CU-19 Consultar movimientos de stock (solo Administrador). La autorización se aplica en el
/// servidor (RNF-01): un Cajero que llama al ajuste recibe 403 aunque la pantalla no lo muestre (CP-35).
/// </summary>
[ApiController]
[Route("api/stock")]
[Authorize(Policy = Politicas.Cajero)]
public class StockController(StockServicio servicio) : ControllerBase
{
    [HttpPost("mermas")]
    public Task<List<MovimientoDto>> RegistrarMermas(RegistrarMermasDto datos, CancellationToken ct) =>
        servicio.RegistrarMermasAsync(datos, User.UsuarioId(), ct);

    /// <summary>CU-12: alertas de stock mínimo, para Cajero y Administrador (RF-09).</summary>
    [HttpGet("alertas")]
    public Task<List<AlertaStockDto>> Alertas(CancellationToken ct) => servicio.AlertasAsync(ct);

    [HttpPost("ajustes")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ResultadoAjusteDto> Ajustar(AjusteStockDto datos, CancellationToken ct) =>
        servicio.AjustarAsync(datos, User.UsuarioId(), ct);

    [HttpGet("movimientos")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<List<MovimientoDto>> Movimientos([FromQuery] int? productoId, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta,
        [FromQuery] TipoMovimiento? tipo, CancellationToken ct) =>
        servicio.ListarAsync(productoId, desde, hasta, tipo, ct);
}
