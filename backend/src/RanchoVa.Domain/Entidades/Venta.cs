using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Caja del local (CU-09, CU-11). Solo puede haber una abierta (RN-07): ventas y salidas requieren caja abierta.
/// Al cerrar se hace el arqueo: efectivo esperado contra efectivo contado (RN-08).
/// </summary>
public class Caja
{
    public const int LargoMaximoComentario = 200;

    public int Id { get; private set; }
    public EstadoCaja Estado { get; private set; } = EstadoCaja.Abierta;
    public DateTime FechaApertura { get; private set; }
    public int UsuarioAperturaId { get; private set; }
    public decimal MontoInicial { get; private set; }

    public DateTime? FechaCierre { get; private set; }
    public int? UsuarioCierreId { get; private set; }
    public decimal? EfectivoEsperado { get; private set; }
    public decimal? EfectivoContado { get; private set; }
    public decimal? Diferencia { get; private set; }
    public string? Comentario { get; private set; }

    private Caja() { } // Requerido por EF Core

    /// <summary>CU-09: la apertura. Que no haya otra abierta lo controla el servicio (RN-07, CP-70).</summary>
    public Caja(decimal montoInicial, int usuarioId, DateTime ahora)
    {
        if (montoInicial < 0 || decimal.Round(montoInicial, 2) != montoInicial)
            throw new ReglaNegocioException("El efectivo inicial no puede ser negativo y admite hasta 2 decimales.");

        MontoInicial = montoInicial;
        UsuarioAperturaId = usuarioId;
        FechaApertura = ahora;
    }

    public bool EstaAbierta => Estado == EstadoCaja.Abierta;

    /// <summary>
    /// RN-08: efectivo esperado = monto inicial + ventas en efectivo − salidas − anulaciones en efectivo.
    /// Se recibe el movimiento neto de efectivo (ventas − salidas − anulaciones).
    /// </summary>
    public decimal CalcularEfectivoEsperado(decimal efectivoNeto) => MontoInicial + efectivoNeto;

    /// <summary>
    /// CU-11: cierra la caja con el arqueo. Si hay diferencia, exige un comentario y queda
    /// «cerrada con diferencia» para que la revise el Administrador (CP-07).
    /// </summary>
    public void Cerrar(decimal efectivoNeto, decimal efectivoContado, string? comentario, int usuarioId, DateTime ahora)
    {
        if (!EstaAbierta)
            throw new ReglaNegocioException("La caja ya está cerrada.");
        if (efectivoContado < 0 || decimal.Round(efectivoContado, 2) != efectivoContado)
            throw new ReglaNegocioException("El efectivo contado no puede ser negativo y admite hasta 2 decimales.");

        var esperado = CalcularEfectivoEsperado(efectivoNeto);
        var diferencia = efectivoContado - esperado;
        var texto = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();

        if (diferencia != 0 && texto is null)
            throw new ReglaNegocioException($"Hay una diferencia de ${diferencia:N2}: escribí un comentario para cerrar la caja.");
        if (texto is not null && texto.Length > LargoMaximoComentario)
            throw new ReglaNegocioException($"El comentario admite hasta {LargoMaximoComentario} caracteres.");

        EfectivoEsperado = esperado;
        EfectivoContado = efectivoContado;
        Diferencia = diferencia;
        Comentario = texto;
        UsuarioCierreId = usuarioId;
        FechaCierre = ahora;
        Estado = diferencia == 0 ? EstadoCaja.Cerrada : EstadoCaja.CerradaConDiferencia;
    }
}

/// <summary>
/// Venta de mostrador (CU-07, RF-06). Guarda en cada línea el precio y el costo vigentes (RN-04),
/// tiene un único medio de pago (RN-05) y se registra en la caja abierta (RN-07).
/// El número de venta es su Id: correlativo y sin repetirse, es el número del comprobante interno (RN-19).
/// </summary>
public class Venta
{
    private readonly List<LineaVenta> _lineas = [];

    public int Id { get; private set; }
    public int CajaId { get; private set; }
    public DateTime Fecha { get; private set; }
    public int UsuarioId { get; private set; }
    public Usuario? Cajero { get; private set; }

    /// <summary>Opcional: sin cliente es una venta a consumidor final (RN-10).</summary>
    public int? ClienteId { get; private set; }
    public Cliente? Cliente { get; private set; }

    public MedioPago Medio { get; private set; }
    public decimal Total { get; private set; }

    /// <summary>Solo en efectivo: lo que entregó el cliente y el vuelto.</summary>
    public decimal? Entregado { get; private set; }
    public decimal? Vuelto { get; private set; }

    /// <summary>RN-01: algún producto quedó con stock negativo; el Administrador lo revisa con un ajuste.</summary>
    public bool ParaRevision { get; private set; }

    /// <summary>RN-06: la venta anulada queda registrada con fecha, usuario, motivo y la caja que devolvió el importe.</summary>
    public EstadoVenta Estado { get; private set; } = EstadoVenta.Confirmada;
    public DateTime? FechaAnulacion { get; private set; }
    public int? UsuarioAnulacionId { get; private set; }
    public string? MotivoAnulacion { get; private set; }
    public int? CajaAnulacionId { get; private set; }

    public const int LargoMaximoMotivo = 200;

    public IReadOnlyCollection<LineaVenta> Lineas => _lineas;

    private Venta() { } // Requerido por EF Core

    public Venta(Caja caja, int usuarioId, Cliente? cliente, DateTime ahora)
    {
        if (!caja.EstaAbierta)
            throw new ReglaNegocioException("La caja está cerrada: abrí una caja para vender."); // CP-08
        if (cliente is not null && !cliente.Activo)
            throw new ReglaNegocioException("El cliente está desactivado.");

        CajaId = caja.Id;
        UsuarioId = usuarioId;
        ClienteId = cliente?.Id;
        Cliente = cliente;
        Fecha = ahora;
    }

    /// <summary>Agrega un producto con el precio y el costo vigentes (RN-04). Las cantidades siguen RN-12.</summary>
    /// <summary>Total de descuentos de la venta (RN-22).</summary>
    public decimal TotalDescuentos => _lineas.Sum(l => l.ImporteDescuento);

    public LineaVenta AgregarLinea(Producto producto, decimal cantidad, Descuento? descuento = null)
    {
        if (!producto.Activo)
            throw new ReglaNegocioException($"{producto.Nombre} está inactivo y no se puede vender (RN-12).");
        if (cantidad <= 0)
            throw new ReglaNegocioException($"{producto.Nombre}: la cantidad debe ser mayor a cero.");
        producto.ValidarCantidad(cantidad);

        var linea = new LineaVenta(producto, cantidad, descuento);
        _lineas.Add(linea);
        Total = _lineas.Sum(l => l.Importe - l.ImporteDescuento);
        return linea;
    }

    /// <summary>
    /// Confirma la venta: valida el pago, descuenta el stock y devuelve un movimiento por línea.
    /// Si algún producto queda con stock negativo, la venta se marca para revisión (RN-01, CP-02).
    /// </summary>
    public List<MovimientoStock> Confirmar(MedioPago medio, decimal? entregado, IReadOnlyDictionary<int, Producto> productos)
    {
        if (_lineas.Count == 0)
            throw new ReglaNegocioException("Agregá al menos un producto a la venta.");
        if (!Enum.IsDefined(medio))
            throw new ReglaNegocioException("Elegí el medio de pago: efectivo, débito o transferencia.");

        Medio = medio;
        if (medio == MedioPago.Efectivo)
        {
            // Si no se indica lo entregado, se toma el importe justo.
            var recibido = entregado ?? Total;
            if (recibido < Total)
                throw new ReglaNegocioException($"Lo entregado (${recibido:N2}) es menor que el total (${Total:N2})."); // CP-72
            Entregado = recibido;
            Vuelto = recibido - Total;
        }

        var movimientos = new List<MovimientoStock>();
        foreach (var linea in _lineas)
        {
            var producto = productos[linea.ProductoId];
            var stockResultante = producto.DescontarStock(linea.Cantidad);
            if (stockResultante < 0)
                ParaRevision = true;
            movimientos.Add(MovimientoStock.PorVenta(producto, linea.Cantidad, stockResultante, this));
        }
        return movimientos;
    }

    /// <summary>
    /// CU-08 Anular venta (RN-06): solo el Administrador (se controla en el servidor, CP-05), con motivo.
    /// Repone el stock con un movimiento inverso por línea y descuenta el importe de la caja abierta (CP-06).
    /// </summary>
    public List<MovimientoStock> Anular(Caja cajaAbierta, int usuarioId, string? motivo, DateTime ahora)
    {
        if (Estado == EstadoVenta.Anulada)
            throw new ReglaNegocioException($"La venta {Id} ya está anulada.");
        if (!cajaAbierta.EstaAbierta)
            throw new ReglaNegocioException("Para anular hay que tener la caja abierta: el importe se devuelve desde la caja (RN-06).");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ReglaNegocioException("La anulación requiere un motivo (RN-06).");
        motivo = motivo.Trim();
        if (motivo.Length > LargoMaximoMotivo)
            throw new ReglaNegocioException($"El motivo admite hasta {LargoMaximoMotivo} caracteres.");

        var movimientos = new List<MovimientoStock>();
        foreach (var linea in _lineas)
        {
            var producto = linea.Producto ?? throw new InvalidOperationException("Faltan los productos de la venta.");
            var stockResultante = producto.SumarStock(linea.Cantidad);
            movimientos.Add(MovimientoStock.PorAnulacion(producto, linea.Cantidad, stockResultante, this, usuarioId, ahora));
        }

        Estado = EstadoVenta.Anulada;
        FechaAnulacion = ahora;
        UsuarioAnulacionId = usuarioId;
        MotivoAnulacion = motivo;
        CajaAnulacionId = cajaAbierta.Id;
        return movimientos;
    }
}

/// <summary>Línea de venta: guarda el precio y el costo vigentes al momento de vender (RN-04).</summary>
public class LineaVenta
{
    public int Id { get; private set; }
    public int VentaId { get; private set; }
    public int ProductoId { get; private set; }
    public Producto? Producto { get; private set; }
    public decimal Cantidad { get; private set; }
    public decimal PrecioUnitario { get; private set; }

    /// <summary>Costo de referencia al vender; nulo si el producto nunca tuvo un ingreso.</summary>
    public decimal? CostoUnitario { get; private set; }

    public decimal Importe { get; private set; }

    /// <summary>RN-22: descuento aplicado a la línea (el mayor que le corresponde) y su importe.</summary>
    public int? DescuentoId { get; private set; }
    public string? DescuentoNombre { get; private set; }
    public decimal PorcentajeDescuento { get; private set; }
    public decimal ImporteDescuento { get; private set; }

    private LineaVenta() { } // Requerido por EF Core

    internal LineaVenta(Producto producto, decimal cantidad, Descuento? descuento = null)
    {
        ProductoId = producto.Id;
        Producto = producto;
        Cantidad = cantidad;
        PrecioUnitario = producto.PrecioVenta;
        CostoUnitario = producto.CostoReferencia;
        // Productos por kg: 1,250 kg × $89 = $111,25. Se redondea a 2 decimales.
        Importe = decimal.Round(cantidad * producto.PrecioVenta, 2);

        if (descuento is not null)
        {
            DescuentoId = descuento.Id;
            DescuentoNombre = descuento.Nombre;
            PorcentajeDescuento = descuento.Porcentaje;
            ImporteDescuento = CalcularDescuento(Importe, descuento.Porcentaje);
        }
    }

    /// <summary>Importe del descuento redondeado a 2 decimales (RN-22).</summary>
    public static decimal CalcularDescuento(decimal importe, decimal porcentaje) => decimal.Round(importe * porcentaje / 100m, 2);
}

/// <summary>
/// CU-10 Registrar salida de caja: efectivo que sale de la caja abierta (pago a un proveedor, un gasto,
/// un retiro), con concepto. Se descuenta del efectivo esperado en el arqueo (RN-08).
/// </summary>
public class SalidaCaja
{
    public const int LargoMaximoConcepto = 150;

    public int Id { get; private set; }
    public int CajaId { get; private set; }
    public DateTime Fecha { get; private set; }
    public int UsuarioId { get; private set; }
    public Usuario? Usuario { get; private set; }
    public CategoriaSalida Categoria { get; private set; }
    public string Concepto { get; private set; } = string.Empty;
    public decimal Importe { get; private set; }

    private SalidaCaja() { } // Requerido por EF Core

    public SalidaCaja(Caja caja, CategoriaSalida categoria, string? concepto, decimal importe, int usuarioId, DateTime ahora)
    {
        if (!caja.EstaAbierta)
            throw new ReglaNegocioException("La caja está cerrada: no admite salidas (RN-07).");
        if (!Enum.IsDefined(categoria))
            throw new ReglaNegocioException("Elegí el tipo de salida.");
        if (string.IsNullOrWhiteSpace(concepto))
            throw new ReglaNegocioException("La salida necesita un concepto (por ejemplo, «Pago a Puesto 14»).");
        concepto = concepto.Trim();
        if (concepto.Length > LargoMaximoConcepto)
            throw new ReglaNegocioException($"El concepto admite hasta {LargoMaximoConcepto} caracteres.");
        if (importe <= 0 || decimal.Round(importe, 2) != importe)
            throw new ReglaNegocioException("El importe debe ser mayor a cero y admite hasta 2 decimales.");

        CajaId = caja.Id;
        Categoria = categoria;
        Concepto = concepto;
        Importe = importe;
        UsuarioId = usuarioId;
        Fecha = ahora;
    }
}
