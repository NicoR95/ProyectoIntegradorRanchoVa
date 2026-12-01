using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-03: categorías del catálogo.</summary>
[ApiController]
[Route("api/categorias")]
[Authorize(Policy = Politicas.Cajero)]
public class CategoriasController(CategoriaServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<List<CategoriaDto>> Listar([FromQuery] bool incluirInactivas, CancellationToken ct) =>
        servicio.ListarAsync(incluirInactivas && User.IsInRole(Politicas.Administrador), ct);

    [HttpPost]
    [Authorize(Policy = Politicas.Administrador)]
    public async Task<ActionResult<CategoriaDto>> Crear(GuardarCategoriaDto datos, CancellationToken ct)
    {
        var creada = await servicio.CrearAsync(datos, ct);
        return StatusCode(StatusCodes.Status201Created, creada);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<CategoriaDto> Renombrar(int id, GuardarCategoriaDto datos, CancellationToken ct) =>
        servicio.RenombrarAsync(id, datos, ct);
}
