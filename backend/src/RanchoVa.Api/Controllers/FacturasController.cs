using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Application.Archivos;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Servicios;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;

namespace RanchoVa.Api.Controllers;

/// <summary>
/// CU-22 Registrar factura de proveedor y CU-23 Registrar pago a proveedor.
/// Solo el Administrador: un Cajero recibe 403 aunque llame directo a la API (CP-59).
/// </summary>
[ApiController]
[Route("api/facturas")]
[Authorize(Policy = Politicas.Administrador)]
public class FacturasController(FacturaProveedorServicio servicio) : ControllerBase
{
    // Un poco más que el máximo del archivo (5 MB) para dejar lugar a los demás campos del formulario.
    private const long LimiteSolicitud = TiposDeArchivo.TamanoMaximo + 1024 * 1024;

    [HttpGet]
    public Task<List<FacturaProveedorDto>> Listar(
        [FromQuery] int? proveedorId,
        [FromQuery] EstadoFactura? estado,
        [FromQuery] bool soloVencidas,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        CancellationToken ct) =>
        servicio.ListarAsync(new FiltroFacturasDto(proveedorId, estado, soloVencidas, desde, hasta), ct);

    [HttpGet("{id:int}")]
    public Task<FacturaProveedorDto> Obtener(int id, CancellationToken ct) => servicio.ObtenerAsync(id, ct);

    /// <summary>Se envía como formulario (multipart/form-data) porque puede llevar la foto o el PDF.</summary>
    [HttpPost]
    [RequestSizeLimit(LimiteSolicitud)]
    public async Task<ActionResult<FacturaProveedorDto>> Crear([FromForm] FormularioFactura formulario, CancellationToken ct)
    {
        var datos = new CrearFacturaDto(formulario.ProveedorId, formulario.Numero, formulario.Fecha, formulario.Vencimiento, formulario.LeerImporte());

        FacturaProveedorDto creada;
        if (formulario.Archivo is { } archivo)
        {
            await using var contenido = archivo.OpenReadStream();
            creada = await servicio.CrearAsync(datos, new ArchivoSubido(archivo.FileName, archivo.Length, contenido), ct);
        }
        else
        {
            creada = await servicio.CrearAsync(datos, null, ct);
        }

        return CreatedAtAction(nameof(Obtener), new { id = creada.Id }, creada);
    }

    /// <summary>CU-22 flujo 3b: adjuntar o reemplazar el archivo de una factura ya registrada.</summary>
    [HttpPost("{id:int}/archivo")]
    [RequestSizeLimit(LimiteSolicitud)]
    public async Task<FacturaProveedorDto> AdjuntarArchivo(int id, IFormFile archivo, CancellationToken ct)
    {
        await using var contenido = archivo.OpenReadStream();
        return await servicio.AdjuntarArchivoAsync(id, new ArchivoSubido(archivo.FileName, archivo.Length, contenido), ct);
    }

    /// <summary>Devuelve la foto o el PDF para verlo en pantalla. Requiere la sesión del Administrador.</summary>
    [HttpGet("{id:int}/archivo")]
    public async Task<IActionResult> VerArchivo(int id, CancellationToken ct)
    {
        var archivo = await servicio.ObtenerArchivoAsync(id, ct);
        return File(archivo.Contenido, archivo.Tipo, archivo.Nombre);
    }

    [HttpPost("{id:int}/pagos")]
    public Task<FacturaProveedorDto> RegistrarPago(int id, RegistrarPagoDto datos, CancellationToken ct) =>
        servicio.RegistrarPagoAsync(id, datos, ct);
}

/// <summary>Campos del formulario de alta de factura (CU-22).</summary>
public sealed class FormularioFactura
{
    public int ProveedorId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public DateOnly? Vencimiento { get; set; }

    /// <summary>
    /// Llega como texto con punto decimal ("12500.50"). Los campos de un formulario se interpretan con la
    /// configuración regional del servidor, y en es-UY el punto separa miles: se convierte con un formato fijo.
    /// </summary>
    public string Importe { get; set; } = string.Empty;

    public IFormFile? Archivo { get; set; }

    public decimal LeerImporte() =>
        decimal.TryParse(Importe, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : throw new ReglaNegocioException("El importe no es un número válido.");
}
