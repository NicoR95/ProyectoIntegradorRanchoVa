using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Controllers;

/// <summary>CU-07 Registrar venta y comprobante interno (RN-19). Cajero y Administrador.</summary>
[ApiController]
[Route("api/ventas")]
[Authorize(Policy = Politicas.Cajero)]
public class VentasController(VentaServicio servicio) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<VentaDto>> Registrar(CrearVentaDto datos, CancellationToken ct)
    {
        var venta = await servicio.RegistrarAsync(datos, User.UsuarioId(), ct);
        return CreatedAtAction(nameof(Comprobante), new { numero = venta.Numero }, venta);
    }

    /// <summary>RN-22: calcula los descuentos antes de cobrar (no guarda nada).</summary>
    [HttpPost("cotizar")]
    public Task<CotizacionDto> Cotizar(CotizarVentaDto datos, CancellationToken ct) => servicio.CotizarAsync(datos, ct);

    [HttpGet]
    public Task<List<VentaDto>> Listar([FromQuery] int? cajaId, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, CancellationToken ct) =>
        servicio.ListarAsync(cajaId, desde, hasta, ct);

    /// <summary>CU-08 Anular venta: solo el Administrador, aplicado en el servidor (CP-05).</summary>
    [HttpPost("{numero:int}/anular")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<VentaDto> Anular(int numero, AnularVentaDto datos, CancellationToken ct) =>
        servicio.AnularAsync(numero, datos, User.UsuarioId(), ct);

    /// <summary>Datos para imprimir o reimprimir el comprobante interno (CP-75).</summary>
    [HttpGet("{numero:int}/comprobante")]
    public Task<ComprobanteDto> Comprobante(int numero, CancellationToken ct) => servicio.ObtenerComprobanteAsync(numero, ct);
}

/// <summary>CU-09 Abrir caja y CU-11 Cerrar caja y hacer arqueo. Cajero y Administrador.</summary>
[ApiController]
[Route("api/caja")]
[Authorize(Policy = Politicas.Cajero)]
public class CajaController(CajaServicio servicio) : ControllerBase
{
    /// <summary>La caja abierta con sus totales; 204 si no hay ninguna.</summary>
    [HttpGet("actual")]
    public async Task<ActionResult<CajaDto>> Actual(CancellationToken ct)
    {
        var caja = await servicio.ObtenerAbiertaAsync(ct);
        if (caja is null)
            return NoContent();
        return caja;
    }

    [HttpGet]
    public Task<List<CajaDto>> Listar(CancellationToken ct) => servicio.ListarAsync(ct);

    [HttpPost("abrir")]
    public Task<CajaDto> Abrir(AbrirCajaDto datos, CancellationToken ct) => servicio.AbrirAsync(datos, User.UsuarioId(), ct);

    [HttpPost("cerrar")]
    public Task<CajaDto> Cerrar(CerrarCajaDto datos, CancellationToken ct) => servicio.CerrarAsync(datos, User.UsuarioId(), ct);

    /// <summary>CU-10: salidas de la caja abierta.</summary>
    [HttpGet("salidas")]
    public Task<List<SalidaCajaDto>> Salidas(CancellationToken ct) => servicio.ListarSalidasAsync(ct);

    [HttpPost("salidas")]
    public Task<SalidaCajaDto> RegistrarSalida(CrearSalidaCajaDto datos, CancellationToken ct) =>
        servicio.RegistrarSalidaAsync(datos, User.UsuarioId(), ct);
}

/// <summary>Clientes: búsqueda y alta rápida desde la caja. Cajero y Administrador.</summary>
[ApiController]
[Route("api/clientes")]
[Authorize(Policy = Politicas.Cajero)]
public class ClientesController(ClienteServicio servicio) : ControllerBase
{
    /// <summary>Buscador de la caja (por cédula o nombre). Con «todos», la lista completa para la gestión (Administrador).</summary>
    [HttpGet]
    public Task<List<ClienteDto>> Buscar([FromQuery] string? texto, [FromQuery] bool todos, [FromQuery] bool incluirInactivos, CancellationToken ct) =>
        todos && User.IsInRole(Politicas.Administrador)
            ? servicio.ListarAsync(texto, incluirInactivos, ct)
            : servicio.BuscarAsync(texto, ct);

    [HttpPost]
    public async Task<ActionResult<ClienteDto>> Crear(CrearClienteDto datos, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await servicio.CrearAsync(datos, ct));

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ClienteDto> Actualizar(int id, ActualizarClienteDto datos, CancellationToken ct) => servicio.ActualizarAsync(id, datos, ct);

    [HttpPost("{id:int}/desactivar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ClienteDto> Desactivar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, false, ct);

    [HttpPost("{id:int}/activar")]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<ClienteDto> Activar(int id, CancellationToken ct) => servicio.CambiarEstadoAsync(id, true, ct);
}


/// <summary>CU-25 Configurar datos del comercio. Todos los leen (para imprimir); solo el Administrador los cambia.</summary>
[ApiController]
[Route("api/comercio")]
[Authorize(Policy = Politicas.Cajero)]
public class ComercioController(ComercioServicio servicio) : ControllerBase
{
    [HttpGet]
    public Task<DatosComercioDto> Obtener(CancellationToken ct) => servicio.ObtenerAsync(ct);

    [HttpPut]
    [Authorize(Policy = Politicas.Administrador)]
    public Task<DatosComercioDto> Actualizar(DatosComercioDto datos, CancellationToken ct) => servicio.ActualizarAsync(datos, ct);
}
