using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Ingreso de mercadería (CU-05, RF-04): lo que entra al comercio, comprado en el mercado o entregado por un proveedor.
/// Calcula el costo unitario de cada línea con la logística (RN-14), controla el peso contra el rango del empaque (RN-15)
/// y, al confirmarse, suma el stock, actualiza el costo de referencia (RN-02) y genera los movimientos de stock.
/// </summary>
public class IngresoMercaderia
{
    public const int LargoMaximoObservacion = 200;

    private readonly List<LineaIngreso> _lineas = [];

    public int Id { get; private set; }
    public int ProveedorId { get; private set; }
    public Proveedor? Proveedor { get; private set; }
    public OrigenIngreso Origen { get; private set; }
    public DateTime Fecha { get; private set; }

    /// <summary>Factura del mismo proveedor a la que corresponde la mercadería (CU-22).</summary>
    public int? FacturaProveedorId { get; private set; }
    public FacturaProveedor? FacturaProveedor { get; private set; }

    /// <summary>La compra no lleva factura (por ejemplo, un productor que no factura). No queda como pendiente.</summary>
    public bool SinFactura { get; private set; }

    /// <summary>Falta asociar la factura: se muestra como pendiente hasta cargarla o marcar que no corresponde.</summary>
    public bool FacturaPendiente => FacturaProveedorId is null && !SinFactura;

    /// <summary>RN-21: los ingresos que registra el Cajero quedan con costos pendientes.</summary>
    public EstadoIngreso Estado { get; private set; } = EstadoIngreso.Completo;

    /// <summary>Lo que cobra el comprador del mercado por cada bulto en esta compra (RN-14). 0 si es entrega del proveedor.</summary>
    public decimal TarifaComprador { get; private set; }

    public string? Observacion { get; private set; }
    public int UsuarioId { get; private set; }
    public DateTime FechaRegistro { get; private set; }

    public IReadOnlyCollection<LineaIngreso> Lineas => _lineas;

    private IngresoMercaderia() { } // Requerido por EF Core

    public IngresoMercaderia(Proveedor proveedor, OrigenIngreso origen, DateTime fecha, FacturaProveedor? factura,
        decimal tarifaComprador, string? observacion, int usuarioId, bool sinFactura = false)
    {
        if (!proveedor.Activo)
            throw new ReglaNegocioException($"El proveedor «{proveedor.Nombre}» está desactivado.");
        if (!Enum.IsDefined(origen))
            throw new ReglaNegocioException("Elegí el origen: compra en el mercado o entrega del proveedor.");
        if (factura is not null && factura.ProveedorId != proveedor.Id)
            throw new ReglaNegocioException("La factura elegida es de otro proveedor."); // CP-64
        if (tarifaComprador < 0 || decimal.Round(tarifaComprador, 2) != tarifaComprador)
            throw new ReglaNegocioException("La tarifa del comprador no puede ser negativa y admite hasta 2 decimales.");

        var obs = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim();
        if (obs is not null && obs.Length > LargoMaximoObservacion)
            throw new ReglaNegocioException($"La observación admite hasta {LargoMaximoObservacion} caracteres.");

        ProveedorId = proveedor.Id;
        Proveedor = proveedor;
        Origen = origen;
        Fecha = fecha;
        FacturaProveedorId = factura?.Id;
        FacturaProveedor = factura;
        SinFactura = factura is null && sinFactura;
        // RN-14: la entrega del proveedor no lleva logística, aunque se haya mandado una tarifa.
        TarifaComprador = origen == OrigenIngreso.CompraMercado ? tarifaComprador : 0;
        Observacion = obs;
        UsuarioId = usuarioId;
        FechaRegistro = DateTime.UtcNow;
    }

    public decimal TotalMercaderia => _lineas.Sum(l => l.CostoMercaderia);
    public decimal TotalLogistica => _lineas.Sum(l => l.CostoFlete + l.CostoComprador);
    public decimal Total => TotalMercaderia + TotalLogistica;

    /// <summary>
    /// Línea por empaque: por ejemplo, 10 cajones de naranja a $800 cada uno, con 230 kg en total.
    /// Si el peso por empaque queda fuera del rango, hay que confirmarlo (RN-15, CP-62).
    /// </summary>
    public LineaIngreso AgregarLineaPorEmpaque(Producto producto, TipoEmpaque empaque, RangoEmpaque? rango,
        int cantidadEmpaques, decimal precioPorEmpaque, decimal cantidad, bool pesoConfirmado)
    {
        if (cantidadEmpaques <= 0)
            throw new ReglaNegocioException($"{producto.Nombre}: la cantidad de empaques debe ser mayor a cero.");
        ValidarImporte(precioPorEmpaque, $"{producto.Nombre}: el precio por empaque");
        ValidarProductoYCantidad(producto, cantidad);

        var fueraDeRango = ControlarRango(producto, empaque, rango, cantidadEmpaques, cantidad, pesoConfirmado);

        var esMercado = Origen == OrigenIngreso.CompraMercado;
        var linea = new LineaIngreso(
            producto,
            empaque.Id,
            cantidadEmpaques,
            precioPorEmpaque,
            cantidad,
            costoMercaderia: cantidadEmpaques * precioPorEmpaque,
            tarifaFlete: esMercado ? empaque.TarifaFlete : 0,
            tarifaComprador: esMercado && empaque.CuentaComoBulto ? TarifaComprador : 0, // CP-63: la plancha no paga comprador
            fueraDeRango);

        _lineas.Add(linea);
        return linea;
    }

    /// <summary>
    /// RN-21: línea de recepción, sin precios (la registra el Cajero). Igual se controla el peso contra el
    /// rango del empaque (RN-15). El ingreso queda con los costos pendientes.
    /// </summary>
    public LineaIngreso AgregarLineaRecepcion(Producto producto, TipoEmpaque? empaque, RangoEmpaque? rango,
        int? cantidadEmpaques, decimal cantidad, bool pesoConfirmado)
    {
        ValidarProductoYCantidad(producto, cantidad);
        var fueraDeRango = false;
        if (empaque is not null)
        {
            if (cantidadEmpaques is not > 0)
                throw new ReglaNegocioException($"{producto.Nombre}: la cantidad de empaques debe ser mayor a cero.");
            fueraDeRango = ControlarRango(producto, empaque, rango, cantidadEmpaques.Value, cantidad, pesoConfirmado);
        }

        var linea = new LineaIngreso(producto, empaque?.Id, empaque is null ? null : cantidadEmpaques, null, cantidad,
            costoMercaderia: 0, tarifaFlete: 0, tarifaComprador: 0, fueraDeRango);
        _lineas.Add(linea);
        Estado = EstadoIngreso.CostosPendientes;
        return linea;
    }

    /// <summary>
    /// RN-21: el Administrador completa los precios de un ingreso con costos pendientes. Se calculan la
    /// logística (RN-14) y el costo unitario, y se actualiza el costo de referencia (RN-02). El stock no
    /// cambia: ya había entrado al recibir la mercadería.
    /// </summary>
    public void CompletarCostos(IReadOnlyDictionary<int, decimal> precioPorLinea, decimal tarifaComprador,
        IReadOnlyDictionary<int, TipoEmpaque> empaques, IReadOnlyDictionary<int, Producto> productos)
    {
        if (Estado != EstadoIngreso.CostosPendientes)
            throw new ReglaNegocioException("Este ingreso ya tiene los costos completos.");
        if (tarifaComprador < 0 || decimal.Round(tarifaComprador, 2) != tarifaComprador)
            throw new ReglaNegocioException("La tarifa del comprador no puede ser negativa y admite hasta 2 decimales.");
        var esMercado = Origen == OrigenIngreso.CompraMercado;
        TarifaComprador = esMercado ? tarifaComprador : 0;

        foreach (var linea in _lineas)
        {
            var nombre = productos.TryGetValue(linea.ProductoId, out var p) ? p.Nombre : $"Producto {linea.ProductoId}";
            if (!precioPorLinea.TryGetValue(linea.Id, out var precio))
                throw new ReglaNegocioException($"{nombre}: falta el precio.");

            if (linea.TipoEmpaqueId is { } tipoId)
            {
                ValidarImporte(precio, $"{nombre}: el precio por empaque");
                var empaque = empaques[tipoId];
                linea.DefinirCostos(precio, linea.CantidadEmpaques!.Value * precio,
                    esMercado ? empaque.TarifaFlete : 0,
                    esMercado && empaque.CuentaComoBulto ? TarifaComprador : 0);
            }
            else
            {
                ValidarImporte(precio, $"{nombre}: el costo unitario");
                linea.DefinirCostos(null, decimal.Round(linea.Cantidad * precio, 2), 0, 0);
            }
        }

        ActualizarCostosDeReferencia(productos);
        Estado = EstadoIngreso.Completo;
    }

    /// <summary>
    /// RN-21: el ingreso que registra el Cajero (con sus precios) queda pendiente de confirmación.
    /// El stock entra al confirmar el registro; el costo de referencia, recién cuando el Administrador lo confirma.
    /// </summary>
    public void DejarPendienteDeConfirmacion()
    {
        if (_lineas.Count > 0)
            throw new ReglaNegocioException("Marcá el ingreso como pendiente antes de agregar las líneas.");
        Estado = EstadoIngreso.CostosPendientes;
    }

    /// <summary>CU-22: asocia la factura del proveedor después de registrar el ingreso.</summary>
    public void AsociarFactura(FacturaProveedor factura)
    {
        if (factura.ProveedorId != ProveedorId)
            throw new ReglaNegocioException("La factura elegida es de otro proveedor."); // CP-64
        FacturaProveedorId = factura.Id;
        FacturaProveedor = factura;
        SinFactura = false;
    }

    /// <summary>La compra no lleva factura: deja de figurar como pendiente.</summary>
    public void MarcarSinFactura()
    {
        if (FacturaProveedorId is not null)
            throw new ReglaNegocioException("El ingreso ya tiene una factura asociada.");
        SinFactura = true;
    }

    /// <summary>Línea directa: cantidad y costo unitario, sin empaque ni logística (por ejemplo, 24 aguas a $50, CP-61).</summary>
    public LineaIngreso AgregarLineaDirecta(Producto producto, decimal cantidad, decimal costoUnitario)
    {
        ValidarProductoYCantidad(producto, cantidad);
        ValidarImporte(costoUnitario, $"{producto.Nombre}: el costo unitario");

        var linea = new LineaIngreso(producto, null, null, null, cantidad,
            costoMercaderia: decimal.Round(cantidad * costoUnitario, 2), tarifaFlete: 0, tarifaComprador: 0, fueraDeRango: false);
        _lineas.Add(linea);
        return linea;
    }

    /// <summary>
    /// Confirma el ingreso: suma el stock, actualiza el costo de referencia (RN-02) y devuelve un movimiento
    /// de stock por línea (CP-66). Si un producto aparece en varias líneas, su costo de referencia es el
    /// promedio ponderado por cantidad (CP-65).
    /// </summary>
    public List<MovimientoStock> Confirmar(IReadOnlyDictionary<int, Producto> productos)
    {
        if (_lineas.Count == 0)
            throw new ReglaNegocioException("Agregá al menos un producto al ingreso.");

        var movimientos = new List<MovimientoStock>();
        foreach (var linea in _lineas)
        {
            var producto = productos[linea.ProductoId];
            var stockResultante = producto.SumarStock(linea.Cantidad);
            movimientos.Add(MovimientoStock.PorIngreso(producto, linea.Cantidad, stockResultante, this));
        }

        // Con costos pendientes (RN-21) el costo de referencia se actualiza recién al completarlos.
        if (Estado == EstadoIngreso.Completo)
            ActualizarCostosDeReferencia(productos);
        return movimientos;
    }

    private void ActualizarCostosDeReferencia(IReadOnlyDictionary<int, Producto> productos)
    {
        foreach (var grupo in _lineas.GroupBy(l => l.ProductoId))
        {
            var costoTotal = grupo.Sum(l => l.CostoTotal);
            var cantidadTotal = grupo.Sum(l => l.Cantidad);
            productos[grupo.Key].ActualizarCostoReferencia(costoTotal / cantidadTotal);
        }
    }

    /// <summary>RN-15: devuelve si el peso por empaque quedó fuera del rango; si no se confirmó, lo rechaza (CP-62).</summary>
    private static bool ControlarRango(Producto producto, TipoEmpaque empaque, RangoEmpaque? rango, int cantidadEmpaques,
        decimal cantidad, bool pesoConfirmado)
    {
        if (producto.Unidad != UnidadMedida.Kg || rango is null)
            return false;
        var pesoPorEmpaque = cantidad / cantidadEmpaques;
        var fuera = !rango.Incluye(pesoPorEmpaque);
        if (fuera && !pesoConfirmado)
            throw new ReglaNegocioException(
                $"{producto.Nombre}: {pesoPorEmpaque:0.###} kg por {empaque.Nombre.ToLowerInvariant()} está fuera del rango " +
                $"({rango.PesoMinimo:0.###} a {rango.PesoMaximo:0.###} kg). Revisá el peso o confirmalo.");
        return fuera;
    }

    private static void ValidarProductoYCantidad(Producto producto, decimal cantidad)
    {
        if (!producto.Activo)
            throw new ReglaNegocioException($"{producto.Nombre} está inactivo. Activalo antes de ingresar mercadería.");
        if (cantidad <= 0)
            throw new ReglaNegocioException($"{producto.Nombre}: la cantidad debe ser mayor a cero.");
        producto.ValidarCantidad(cantidad); // RN-12, CP-30
    }

    private static void ValidarImporte(decimal importe, string que)
    {
        if (importe <= 0)
            throw new ReglaNegocioException($"{que} debe ser mayor a cero.");
        if (decimal.Round(importe, 2) != importe)
            throw new ReglaNegocioException($"{que} admite hasta 2 decimales.");
    }
}

/// <summary>
/// Línea de un ingreso. Guarda las tarifas con que se calculó, para que un cambio posterior de tarifas
/// no altere los ingresos ya registrados (CP-68).
/// </summary>
public class LineaIngreso
{
    public int Id { get; private set; }
    public int IngresoMercaderiaId { get; private set; }
    public int ProductoId { get; private set; }
    public Producto? Producto { get; private set; }

    public int? TipoEmpaqueId { get; private set; }
    public TipoEmpaque? TipoEmpaque { get; private set; }
    public int? CantidadEmpaques { get; private set; }
    public decimal? PrecioPorEmpaque { get; private set; }

    /// <summary>Cantidad que entra al stock: kg o unidades, según el producto.</summary>
    public decimal Cantidad { get; private set; }

    public decimal CostoMercaderia { get; private set; }
    public decimal TarifaFleteAplicada { get; private set; }
    public decimal TarifaCompradorAplicada { get; private set; }
    public decimal CostoFlete { get; private set; }
    public decimal CostoComprador { get; private set; }

    /// <summary>(mercadería + flete + comprador) / cantidad, redondeado a 2 decimales (RN-14).</summary>
    public decimal CostoUnitario { get; private set; }

    /// <summary>El peso por empaque quedó fuera del rango y se confirmó igual (RN-15).</summary>
    public bool FueraDeRango { get; private set; }

    private LineaIngreso() { } // Requerido por EF Core

    internal LineaIngreso(Producto producto, int? tipoEmpaqueId, int? cantidadEmpaques, decimal? precioPorEmpaque,
        decimal cantidad, decimal costoMercaderia, decimal tarifaFlete, decimal tarifaComprador, bool fueraDeRango)
    {
        ProductoId = producto.Id;
        Producto = producto;
        TipoEmpaqueId = tipoEmpaqueId;
        CantidadEmpaques = cantidadEmpaques;
        PrecioPorEmpaque = precioPorEmpaque;
        Cantidad = cantidad;
        CostoMercaderia = costoMercaderia;
        TarifaFleteAplicada = tarifaFlete;
        TarifaCompradorAplicada = tarifaComprador;
        CostoFlete = (cantidadEmpaques ?? 0) * tarifaFlete;
        CostoComprador = (cantidadEmpaques ?? 0) * tarifaComprador;
        CostoUnitario = decimal.Round(CostoTotal / cantidad, 2);
        FueraDeRango = fueraDeRango;
    }

    public decimal CostoTotal => CostoMercaderia + CostoFlete + CostoComprador;

    /// <summary>RN-21: precios cargados después por el Administrador. Recalcula logística y costo unitario.</summary>
    internal void DefinirCostos(decimal? precioPorEmpaque, decimal costoMercaderia, decimal tarifaFlete, decimal tarifaComprador)
    {
        PrecioPorEmpaque = precioPorEmpaque;
        CostoMercaderia = costoMercaderia;
        TarifaFleteAplicada = tarifaFlete;
        TarifaCompradorAplicada = tarifaComprador;
        CostoFlete = (CantidadEmpaques ?? 0) * tarifaFlete;
        CostoComprador = (CantidadEmpaques ?? 0) * tarifaComprador;
        CostoUnitario = decimal.Round(CostoTotal / Cantidad, 2);
    }
}

/// <summary>
/// Movimiento de stock (CU-19): cada vez que cambia el stock de un producto queda registrado qué pasó,
/// cuánto, quién y cuál fue el stock resultante. Lo generan el ingreso (CU-05) y, más adelante, la merma,
/// el ajuste y la venta.
/// </summary>
public class MovimientoStock
{
    public const int LargoMaximoDetalle = 200;

    public int Id { get; private set; }
    public int ProductoId { get; private set; }
    public Producto? Producto { get; private set; }
    public TipoMovimiento Tipo { get; private set; }

    /// <summary>Positiva si entra stock, negativa si sale.</summary>
    public decimal Cantidad { get; private set; }

    public decimal StockResultante { get; private set; }
    public DateTime Fecha { get; private set; }
    public int UsuarioId { get; private set; }
    public string Detalle { get; private set; } = string.Empty;

    public int? IngresoMercaderiaId { get; private set; }
    public IngresoMercaderia? IngresoMercaderia { get; private set; }

    public int? VentaId { get; private set; }
    public Venta? Venta { get; private set; }

    /// <summary>Solo en las mermas (CU-06): turno de reposición, motivo y piezas contadas (RN-16).</summary>
    public TurnoReposicion? Turno { get; private set; }
    public MotivoMerma? Motivo { get; private set; }
    public int? Piezas { get; private set; }

    private MovimientoStock() { } // Requerido por EF Core

    private static string Recortar(string texto) => texto.Length > LargoMaximoDetalle ? texto[..LargoMaximoDetalle] : texto;

    /// <summary>Salida de stock por una merma (CU-06): la cantidad queda negativa.</summary>
    internal static MovimientoStock PorMerma(Producto producto, decimal cantidad, decimal stockResultante, int usuarioId, DateTime fecha,
        TurnoReposicion turno, MotivoMerma motivo, string? comentario, int? piezas) => new()
    {
        ProductoId = producto.Id,
        Producto = producto,
        Tipo = TipoMovimiento.Merma,
        Cantidad = -cantidad,
        StockResultante = stockResultante,
        Fecha = fecha,
        UsuarioId = usuarioId,
        Turno = turno,
        Motivo = motivo,
        Piezas = piezas,
        Detalle = Recortar(comentario is null ? $"Merma por {motivo.ToString().ToLowerInvariant()}" : $"Merma: {comentario}")
    };

    /// <summary>Corrección tras un conteo (CU-18): positiva si sobraba mercadería, negativa si faltaba.</summary>
    internal static MovimientoStock PorAjuste(Producto producto, decimal diferencia, decimal stockResultante, int usuarioId, DateTime fecha, string motivo) => new()
    {
        ProductoId = producto.Id,
        Producto = producto,
        Tipo = TipoMovimiento.Ajuste,
        Cantidad = diferencia,
        StockResultante = stockResultante,
        Fecha = fecha,
        UsuarioId = usuarioId,
        Detalle = Recortar($"Ajuste: {motivo}")
    };

    /// <summary>Salida de stock por una venta (CU-07): la cantidad queda negativa.</summary>
    internal static MovimientoStock PorVenta(Producto producto, decimal cantidad, decimal stockResultante, Venta venta) => new()
    {
        ProductoId = producto.Id,
        Producto = producto,
        Tipo = TipoMovimiento.Venta,
        Cantidad = -cantidad,
        StockResultante = stockResultante,
        Fecha = venta.Fecha,
        UsuarioId = venta.UsuarioId,
        Detalle = "Venta de mostrador",
        Venta = venta
    };

    /// <summary>CU-08: devolución al stock por la anulación de una venta.</summary>
    internal static MovimientoStock PorAnulacion(Producto producto, decimal cantidad, decimal stockResultante, Venta venta, int usuarioId, DateTime fecha) => new()
    {
        ProductoId = producto.Id,
        Producto = producto,
        Tipo = TipoMovimiento.AnulacionVenta,
        Cantidad = cantidad,
        StockResultante = stockResultante,
        Fecha = fecha,
        UsuarioId = usuarioId,
        Detalle = $"Anulación de la venta N.º {venta.Id}",
        VentaId = venta.Id
    };

    internal static MovimientoStock PorIngreso(Producto producto, decimal cantidad, decimal stockResultante, IngresoMercaderia ingreso)
    {
        var detalle = $"Ingreso de mercadería · {ingreso.Proveedor?.Nombre}";
        return new MovimientoStock
        {
            ProductoId = producto.Id,
            Producto = producto,
            Tipo = TipoMovimiento.Ingreso,
            Cantidad = cantidad,
            StockResultante = stockResultante,
            Fecha = ingreso.Fecha,
            UsuarioId = ingreso.UsuarioId,
            Detalle = detalle.Length > LargoMaximoDetalle ? detalle[..LargoMaximoDetalle] : detalle,
            IngresoMercaderia = ingreso
        };
    }
}
