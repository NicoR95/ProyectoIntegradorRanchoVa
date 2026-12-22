using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// CU-03: productos. La consulta la pueden usar ambos roles (venta, merma, alertas);
/// el alta, la edición y la desactivación son solo del Administrador (RNF-01, aplicado en el servidor).
/// </summary>
[ApiController]
[Route("api/productos")]
[Authorize(Policy = Politicas.Cajero)]
public class ProductosController(ProductoServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<List<ProductoDto>> Buscar(
        [FromQuery] string? texto,
        [FromQuery] int? categoriaId,
        [FromQuery] bool incluirInactivos,
        CancellationToken ct) =>
        servicio.BuscarAsync(texto, categoriaId, incluirInactivos && User.IsInRole(Politicas.Administrador), ct);

    [HttpGet("{id:int}")]
    public Task<ProductoDto> Obtener(int id, CancellationToken ct) => servicio.ObtenerAsync(id, ct);

    /// <summary>CP-49 y CP-50: busca un producto activo por el código que lee el lector de código de barras.</summary>
    [HttpGet("codigo/{codigo}")]
    public Task<ProductoDto> ObtenerPorCodigo(string codigo, CancellationToken ct) => servicio.ObtenerPorCodigoAsync(codigo, ct);

    [HttpPost]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<ProductoDto>> Crear(CrearProductoDto datos, CancellationToken ct)
    {
        var creado = await servicio.CrearAsync(datos, ct);
        return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ProductoDto> Actualizar(int id, ActualizarProductoDto datos, CancellationToken ct) =>
        servicio.ActualizarAsync(id, datos, ct, User.UsuarioId());

    [HttpPost("{id:int}/desactivar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ProductoDto> Desactivar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, false, ct);

    [HttpPost("{id:int}/activar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ProductoDto> Activar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, true, ct);
}
