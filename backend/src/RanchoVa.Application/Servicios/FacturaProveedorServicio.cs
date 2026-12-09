using RanchoVa.Application.Archivos;
using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-22 Registrar factura de proveedor y CU-23 Registrar pago a proveedor (RF-14, RN-18).
/// Solo los usa el Administrador (la API lo exige, CP-59).
/// </summary>
public sealed class FacturaProveedorServicio(
    IFacturaProveedorRepositorio facturas,
    IProveedorRepositorio proveedores,
    IAlmacenArchivos almacen,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    public async Task<List<FacturaProveedorDto>> ListarAsync(FiltroFacturasDto filtro, CancellationToken ct)
    {
        var hoy = Hoy();
        var lista = await facturas.ListarAsync(filtro.ProveedorId, filtro.Desde, filtro.Hasta, ct);

        // El estado y el vencimiento se calculan (RN-18), por eso se filtran acá y no en la consulta.
        return lista
            .Where(f => filtro.Estado is null || f.Estado == filtro.Estado)
            .Where(f => !filtro.SoloVencidas || f.EstaVencida(hoy))
            .Select(f => ADto(f, hoy))
            .ToList();
    }

    public async Task<FacturaProveedorDto> ObtenerAsync(int id, CancellationToken ct) =>
        ADto(await ObtenerEntidadAsync(id, ct), Hoy());

    /// <summary>CU-22 flujo básico. El archivo es opcional: se puede adjuntar después (flujo 3b).</summary>
    public async Task<FacturaProveedorDto> CrearAsync(CrearFacturaDto datos, ArchivoSubido? archivo, CancellationToken ct)
    {
        var proveedor = await proveedores.ObtenerAsync(datos.ProveedorId, ct)
            ?? throw new ReglaNegocioException("El proveedor elegido no existe.");
        if (!proveedor.Activo)
            throw new ReglaNegocioException($"El proveedor «{proveedor.Nombre}» está desactivado."); // flujo 1a

        var factura = new FacturaProveedor(datos.ProveedorId, datos.Numero, datos.Fecha, datos.Vencimiento, datos.Importe);

        if (await facturas.ExisteNumeroAsync(factura.ProveedorId, factura.Numero, ct))
            throw new ConflictoException($"Ya hay una factura N.º {factura.Numero} de {proveedor.Nombre}."); // CP-52

        // Se valida el archivo antes de guardar nada (CP-53).
        (MemoryStream Contenido, string Extension, string Tipo)? adjunto = archivo is null ? null : await LeerYValidarAsync(archivo, ct);

        facturas.Agregar(factura);
        await GuardarConArchivoAsync(factura, adjunto, archivo?.NombreOriginal, ct);
        return ADto(factura, Hoy(), proveedor.Nombre);
    }

    /// <summary>CU-22 flujo 3b: adjuntar (o reemplazar) la foto o el PDF de una factura ya registrada.</summary>
    public async Task<FacturaProveedorDto> AdjuntarArchivoAsync(int id, ArchivoSubido archivo, CancellationToken ct)
    {
        var factura = await ObtenerEntidadAsync(id, ct);
        var adjunto = await LeerYValidarAsync(archivo, ct);
        var claveAnterior = factura.ArchivoClave;

        await GuardarConArchivoAsync(factura, adjunto, archivo.NombreOriginal, ct);

        if (claveAnterior is not null)
            almacen.Eliminar(claveAnterior);
        return ADto(factura, Hoy());
    }

    public async Task<ArchivoDescarga> ObtenerArchivoAsync(int id, CancellationToken ct)
    {
        var factura = await ObtenerEntidadAsync(id, ct);
        if (factura.ArchivoClave is null)
            throw new NoEncontradoException("La factura no tiene archivo adjunto.");

        var contenido = almacen.Abrir(factura.ArchivoClave)
            ?? throw new NoEncontradoException("No se encontró el archivo de la factura en el servidor.");
        return new ArchivoDescarga(contenido, factura.ArchivoTipo!, factura.ArchivoNombre ?? $"factura-{factura.Numero}");
    }

    /// <summary>CU-23: pago total o parcial, en efectivo o por transferencia (CP-55 a CP-57).</summary>
    public async Task<FacturaProveedorDto> RegistrarPagoAsync(int id, RegistrarPagoDto datos, CancellationToken ct)
    {
        var factura = await ObtenerEntidadAsync(id, ct);
        factura.RegistrarPago(datos.Fecha, datos.Importe, datos.Medio, datos.Referencia);

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(factura, Hoy());
    }

    private async Task<(MemoryStream Contenido, string Extension, string Tipo)> LeerYValidarAsync(ArchivoSubido archivo, CancellationToken ct)
    {
        if (archivo.Tamano <= 0)
            throw new ReglaNegocioException("El archivo está vacío.");
        if (archivo.Tamano > TiposDeArchivo.TamanoMaximo)
            throw new ReglaNegocioException("El archivo supera los 5 MB. Sacá la foto con menos resolución o comprimí el PDF.");

        var memoria = new MemoryStream();
        await archivo.Contenido.CopyToAsync(memoria, ct);
        if (memoria.Length > TiposDeArchivo.TamanoMaximo)
            throw new ReglaNegocioException("El archivo supera los 5 MB.");

        var tipo = TiposDeArchivo.Detectar(memoria.GetBuffer().AsSpan(0, (int)Math.Min(8, memoria.Length)))
            ?? throw new ReglaNegocioException("Solo se aceptan fotos JPG o PNG y archivos PDF.");

        memoria.Position = 0;
        return (memoria, tipo.Extension, tipo.Tipo);
    }

    // Guarda el archivo y después la base. Si la base falla, borra el archivo para no dejarlo huérfano.
    private async Task GuardarConArchivoAsync(
        FacturaProveedor factura, (MemoryStream Contenido, string Extension, string Tipo)? adjunto, string? nombreOriginal, CancellationToken ct)
    {
        string? clave = null;
        if (adjunto is { } a)
        {
            await using (a.Contenido)
                clave = await almacen.GuardarAsync(a.Contenido, a.Extension, ct);
            factura.AdjuntarArchivo(NombreSeguro(nombreOriginal, a.Extension), clave, a.Tipo);
        }

        try
        {
            await unidadDeTrabajo.GuardarAsync(ct);
        }
        catch
        {
            if (clave is not null) almacen.Eliminar(clave);
            throw;
        }
    }

    // Solo el nombre del archivo, sin carpetas, para mostrarlo y para la descarga.
    private static string NombreSeguro(string? nombre, string extension)
    {
        var limpio = Path.GetFileName(nombre ?? string.Empty).Trim();
        if (limpio.Length == 0) return "factura" + extension;
        return limpio.Length > 100 ? limpio[..100] : limpio;
    }

    private async Task<FacturaProveedor> ObtenerEntidadAsync(int id, CancellationToken ct) =>
        await facturas.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe la factura {id}.");

    private static DateOnly Hoy() => DateOnly.FromDateTime(DateTime.Now);

    private static FacturaProveedorDto ADto(FacturaProveedor f, DateOnly hoy, string? proveedor = null) => new(
        f.Id,
        f.ProveedorId,
        proveedor ?? f.Proveedor?.Nombre ?? string.Empty,
        f.Numero,
        f.Fecha,
        f.Vencimiento,
        f.Importe,
        f.TotalPagado,
        f.Saldo,
        f.Estado,
        f.EstaVencida(hoy),
        f.ArchivoClave is not null,
        f.ArchivoNombre,
        f.Pagos.OrderBy(p => p.Fecha).Select(p => new PagoProveedorDto(p.Id, p.Fecha, p.Importe, p.Medio, p.Referencia)).ToList());
}
