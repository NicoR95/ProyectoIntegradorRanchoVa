using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Factura de un proveedor (CU-22, RF-14) con su foto o PDF adjunto y sus pagos (CU-23).
/// El saldo y el estado no se guardan: se calculan a partir del importe y de los pagos (RN-18).
/// Más adelante, cada ingreso de mercadería (CU-05) se va a asociar a su factura.
/// </summary>
public class FacturaProveedor
{
    public const int LargoMaximoNumero = 30;

    private readonly List<PagoProveedor> _pagos = [];

    public int Id { get; private set; }
    public int ProveedorId { get; private set; }
    public Proveedor? Proveedor { get; private set; }

    /// <summary>Número que figura en la factura. No se repite para un mismo proveedor (RN-18).</summary>
    public string Numero { get; private set; } = string.Empty;

    /// <summary>Fecha y hora de la factura.</summary>
    public DateTime Fecha { get; private set; }

    /// <summary>Solo las facturas a plazo tienen vencimiento.</summary>
    public DateOnly? Vencimiento { get; private set; }

    public decimal Importe { get; private set; }

    // Archivo adjunto: nombre con el que se subió, clave con la que se guardó y tipo (image/jpeg, image/png o application/pdf).
    public string? ArchivoNombre { get; private set; }
    public string? ArchivoClave { get; private set; }
    public string? ArchivoTipo { get; private set; }

    public DateTime FechaRegistro { get; private set; }

    public IReadOnlyCollection<PagoProveedor> Pagos => _pagos;

    private FacturaProveedor() { } // Requerido por EF Core

    public FacturaProveedor(int proveedorId, string numero, DateTime fecha, DateOnly? vencimiento, decimal importe)
    {
        if (string.IsNullOrWhiteSpace(numero))
            throw new ReglaNegocioException("El número de factura es obligatorio.");

        var limpio = numero.Trim().ToUpperInvariant();
        if (limpio.Length > LargoMaximoNumero)
            throw new ReglaNegocioException($"El número de factura admite hasta {LargoMaximoNumero} caracteres.");

        ValidarImporte(importe, "El importe de la factura");

        if (vencimiento is not null && vencimiento < DateOnly.FromDateTime(fecha))
            throw new ReglaNegocioException("El vencimiento no puede ser anterior a la fecha de la factura."); // CP-54

        ProveedorId = proveedorId;
        Numero = limpio;
        Fecha = fecha;
        Vencimiento = vencimiento;
        Importe = importe;
        FechaRegistro = DateTime.UtcNow;
    }

    public decimal TotalPagado => _pagos.Sum(p => p.Importe);

    public decimal Saldo => Importe - TotalPagado;

    public EstadoFactura Estado =>
        Saldo == 0 ? EstadoFactura.Pagada
        : _pagos.Count > 0 ? EstadoFactura.PagoParcial
        : EstadoFactura.Pendiente;

    /// <summary>Tiene saldo y ya pasó su vencimiento (CP-58).</summary>
    public bool EstaVencida(DateOnly hoy) => Saldo > 0 && Vencimiento is not null && Vencimiento < hoy;

    /// <summary>CU-23: registra un pago total o parcial. No puede superar el saldo (RN-18, CP-57).</summary>
    public PagoProveedor RegistrarPago(DateTime fecha, decimal importe, MedioPagoProveedor medio, string? referencia)
    {
        if (Saldo == 0)
            throw new ReglaNegocioException("La factura ya está pagada.");

        ValidarImporte(importe, "El importe del pago");

        if (importe > Saldo)
            throw new ReglaNegocioException($"El pago no puede superar el saldo de la factura (${Saldo:N2}).");

        var pago = new PagoProveedor(fecha, importe, medio, referencia);
        _pagos.Add(pago);
        return pago;
    }

    /// <summary>Asocia el archivo ya guardado (foto o PDF). Si había otro, lo reemplaza.</summary>
    public void AdjuntarArchivo(string nombreOriginal, string clave, string tipo)
    {
        ArchivoNombre = nombreOriginal;
        ArchivoClave = clave;
        ArchivoTipo = tipo;
    }

    private static void ValidarImporte(decimal importe, string que)
    {
        if (importe <= 0)
            throw new ReglaNegocioException($"{que} debe ser mayor a cero.");
        if (decimal.Round(importe, 2) != importe)
            throw new ReglaNegocioException($"{que} admite hasta 2 decimales.");
    }
}

/// <summary>Pago, total o parcial, de una factura de proveedor (CU-23).</summary>
public class PagoProveedor
{
    public const int LargoMaximoReferencia = 50;

    public int Id { get; private set; }
    public int FacturaProveedorId { get; private set; }
    public DateTime Fecha { get; private set; }
    public decimal Importe { get; private set; }
    public MedioPagoProveedor Medio { get; private set; }

    /// <summary>Dato opcional para ubicar el pago, por ejemplo el número de la transferencia.</summary>
    public string? Referencia { get; private set; }

    public DateTime FechaRegistro { get; private set; }

    private PagoProveedor() { } // Requerido por EF Core

    internal PagoProveedor(DateTime fecha, decimal importe, MedioPagoProveedor medio, string? referencia)
    {
        if (!Enum.IsDefined(medio))
            throw new ReglaNegocioException("Elegí el medio de pago: efectivo o transferencia.");

        var refLimpia = string.IsNullOrWhiteSpace(referencia) ? null : referencia.Trim();
        if (refLimpia is not null && refLimpia.Length > LargoMaximoReferencia)
            throw new ReglaNegocioException($"La referencia admite hasta {LargoMaximoReferencia} caracteres.");

        Fecha = fecha;
        Importe = importe;
        Medio = medio;
        Referencia = refLimpia;
        FechaRegistro = DateTime.UtcNow;
    }
}
