using RanchoVa.Application.Comun;
using RanchoVa.Application.Dtos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.Servicios;

/// <summary>
/// CU-07 Registrar venta. La venta, el stock, los movimientos y la caja se guardan juntos en una sola
/// transacción (RNF-07): si algo falla no queda nada a medias.
/// </summary>
public sealed class VentaServicio(
    IVentaRepositorio ventas,
    ICajaRepositorio cajas,
    IProductoRepositorio productos,
    IClienteRepositorio clientes,
    IMovimientoStockRepositorio movimientos,
    IDatosComercioRepositorio comercio,
    IUnidadDeTrabajo unidadDeTrabajo,
    IDescuentoRepositorio? descuentos = null) // RN-22: promociones, cupones y convenios
{
    /// <summary>
    /// RN-22: descuentos que pueden aplicarse en esta venta: promociones vigentes (algunas solo para clientes
    /// registrados), el convenio del cliente y el cupón ingresado. Con estricto, un cupón inválido es un error;
    /// si no, se devuelve el aviso para mostrarlo en la caja.
    /// </summary>
    private async Task<(List<Descuento> Candidatos, Descuento? Cupon, string? Aviso)> CandidatosAsync(
        Cliente? cliente, string? codigoCupon, DateTime ahora, bool estricto, CancellationToken ct)
    {
        var lista = new List<Descuento>();
        if (descuentos is null)
            return (lista, null, null);

        lista.AddRange((await descuentos.ListarPromocionesActivasAsync(ct)).Where(d => d.RigeEn(ahora) && (!d.SoloClientes || cliente is not null)));
        if (cliente?.Convenio is { } convenio && convenio.RigeEn(ahora))
            lista.Add(convenio);

        if (string.IsNullOrWhiteSpace(codigoCupon))
            return (lista, null, null);

        string? aviso = null;
        Descuento? cupon = null;
        try
        {
            var codigo = Descuento.NormalizarCodigo(codigoCupon);
            cupon = await descuentos.ObtenerPorCodigoAsync(codigo, ct);
            if (cupon is null)
                aviso = $"El cupón {codigo} no existe.";
            else if (!cupon.RigeEn(ahora))
                aviso = $"El cupón {codigo} no está vigente hoy o ya se usó todas las veces permitidas."; // CP-87
            else if (cupon.ClienteId is not null && cupon.ClienteId != cliente?.Id)
                aviso = $"El cupón {codigo} es personal: asociá a la venta el cliente al que se le dio."; // CP-89
        }
        catch (ReglaNegocioException ex)
        {
            aviso = ex.Message;
        }

        if (aviso is not null)
        {
            if (estricto) throw new ReglaNegocioException(aviso);
            return (lista, null, aviso);
        }
        lista.Add(cupon!);
        return (lista, cupon, null);
    }

    /// <summary>Muestra la venta con sus descuentos antes de cobrar (RN-22). No guarda nada.</summary>
    public async Task<CotizacionDto> CotizarAsync(CotizarVentaDto datos, CancellationToken ct)
    {
        if (datos.Lineas is null || datos.Lineas.Count == 0)
            return new CotizacionDto([], 0, 0, 0, false, null);

        Cliente? cliente = null;
        if (datos.ClienteId is { } clienteId)
            cliente = await clientes.ObtenerAsync(clienteId, ct) ?? throw new ReglaNegocioException("El cliente elegido no existe.");

        var (candidatos, cupon, aviso) = await CandidatosAsync(cliente, datos.Cupon, DateTime.Now, estricto: false, ct);
        var lineas = new List<LineaCotizadaDto>();
        foreach (var dto in datos.Lineas)
        {
            var producto = await productos.ObtenerAsync(dto.ProductoId, ct) ?? throw new ReglaNegocioException($"El producto {dto.ProductoId} no existe.");
            var importe = decimal.Round(dto.Cantidad * producto.PrecioVenta, 2);
            var mejor = Descuento.ElMejorPara(producto, candidatos);
            var rebaja = mejor is null ? 0 : LineaVenta.CalcularDescuento(importe, mejor.Porcentaje);
            lineas.Add(new LineaCotizadaDto(producto.Id, producto.Nombre, dto.Cantidad, importe, rebaja, mejor?.Porcentaje ?? 0, mejor?.Nombre));
        }

        var subtotal = lineas.Sum(l => l.Importe);
        var totalDescuentos = lineas.Sum(l => l.Descuento);
        var cuponAplicado = cupon is not null && lineas.Any(l => l.DescuentoNombre == cupon.Nombre && l.Porcentaje == cupon.Porcentaje);
        if (cupon is not null && !cuponAplicado)
            aviso = $"El cupón {cupon.Codigo} es válido, pero hay un descuento mayor para estos productos (se aplica el mayor) o no alcanza a ninguno.";
        return new CotizacionDto(lineas, subtotal, totalDescuentos, subtotal - totalDescuentos, cuponAplicado, aviso);
    }

    public async Task<VentaDto> RegistrarAsync(CrearVentaDto datos, int usuarioId, CancellationToken ct)
    {
        if (datos.Lineas is null || datos.Lineas.Count == 0)
            throw new ReglaNegocioException("Agregá al menos un producto a la venta.");

        var caja = await cajas.ObtenerAbiertaAsync(ct)
            ?? throw new ReglaNegocioException("No hay una caja abierta: abrí la caja para empezar a vender."); // CP-03

        Cliente? cliente = null;
        if (datos.ClienteId is { } clienteId)
            cliente = await clientes.ObtenerAsync(clienteId, ct) ?? throw new ReglaNegocioException("El cliente elegido no existe.");

        var ahora = DateTime.Now;
        var venta = new Venta(caja, usuarioId, cliente, ahora);
        var (candidatos, cupon, _) = await CandidatosAsync(cliente, datos.Cupon, ahora, estricto: true, ct);

        // Un mismo producto puede venir en varias líneas (por ejemplo, dos pesadas de banana).
        var cargados = new Dictionary<int, Producto>();
        foreach (var linea in datos.Lineas)
        {
            if (!cargados.TryGetValue(linea.ProductoId, out var producto))
            {
                producto = await productos.ObtenerAsync(linea.ProductoId, ct)
                    ?? throw new ReglaNegocioException($"El producto {linea.ProductoId} no existe.");
                cargados[producto.Id] = producto;
            }
            venta.AgregarLinea(producto, linea.Cantidad, Descuento.ElMejorPara(producto, candidatos)); // RN-22: el mayor
        }

        // El cupón se cuenta como usado si se aplicó en al menos una línea.
        if (cupon is not null && venta.Lineas.Any(l => l.DescuentoId == cupon.Id))
            cupon.RegistrarUso();

        var nuevos = venta.Confirmar(datos.Medio, datos.Entregado, cargados);

        ventas.Agregar(venta);
        foreach (var movimiento in nuevos)
            movimientos.Agregar(movimiento);

        // Un solo guardado = una sola transacción. Si dos cajas venden el mismo producto en el mismo instante,
        // el control de concurrencia del producto rechaza una (409) y se puede reintentar.
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(venta);
    }

    /// <summary>CU-08 Anular venta (RN-06). Venta, stock, movimientos y caja se guardan juntos (RNF-07).</summary>
    public async Task<VentaDto> AnularAsync(int numero, AnularVentaDto datos, int usuarioId, CancellationToken ct)
    {
        var venta = await ventas.ObtenerParaModificarAsync(numero, ct) ?? throw new NoEncontradoException($"No existe la venta {numero}.");
        var caja = await cajas.ObtenerAbiertaAsync(ct)
            ?? throw new ReglaNegocioException("Para anular hay que tener la caja abierta: el importe se devuelve desde la caja (RN-06).");

        foreach (var movimiento in venta.Anular(caja, usuarioId, datos.Motivo, DateTime.Now))
            movimientos.Agregar(movimiento);

        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(venta);
    }

    public async Task<List<VentaDto>> ListarAsync(int? cajaId, DateOnly? desde, DateOnly? hasta, CancellationToken ct) =>
        (await ventas.ListarAsync(cajaId, desde, hasta, ct)).Select(ADto).ToList();

    /// <summary>Comprobante interno para imprimir o reimprimir (RN-19, CP-75).</summary>
    public async Task<ComprobanteDto> ObtenerComprobanteAsync(int numero, CancellationToken ct)
    {
        var venta = await ventas.ObtenerAsync(numero, ct) ?? throw new NoEncontradoException($"No existe la venta {numero}.");
        var datos = await comercio.ObtenerAsync(ct) ?? throw new NoEncontradoException("Faltan los datos del comercio.");
        return new ComprobanteDto(ComercioServicio.ADto(datos), ADto(venta));
    }

    private static VentaDto ADto(Venta v) => new(
        v.Id,
        v.Fecha,
        v.CajaId,
        v.Cajero?.NombreCompleto ?? string.Empty,
        v.ClienteId,
        v.Cliente?.NombreCompleto,
        v.Cliente?.Cedula,
        v.Medio,
        v.Total,
        v.Entregado,
        v.Vuelto,
        v.ParaRevision,
        v.Lineas.Select(l => new LineaVentaDetalleDto(
            l.Producto?.Codigo ?? string.Empty,
            l.Producto?.Nombre ?? string.Empty,
            l.Producto?.Unidad ?? UnidadMedida.Unidad,
            l.Cantidad,
            l.PrecioUnitario,
            l.Importe,
            l.ImporteDescuento,
            l.DescuentoNombre,
            l.PorcentajeDescuento)).ToList(),
        v.TotalDescuentos,
        v.Estado,
        v.FechaAnulacion,
        v.MotivoAnulacion);
}

/// <summary>CU-09 Abrir caja y CU-11 Cerrar caja y hacer arqueo (RN-07, RN-08).</summary>
public sealed class CajaServicio(ICajaRepositorio cajas, IUnidadDeTrabajo unidadDeTrabajo)
{
    /// <summary>La caja abierta con sus totales, o null si no hay ninguna.</summary>
    public async Task<CajaDto?> ObtenerAbiertaAsync(CancellationToken ct)
    {
        var caja = await cajas.ObtenerAbiertaAsync(ct);
        return caja is null ? null : ADto(caja, await cajas.TotalesAsync(caja.Id, ct));
    }

    public async Task<List<CajaDto>> ListarAsync(CancellationToken ct)
    {
        var lista = new List<CajaDto>();
        foreach (var caja in await cajas.ListarAsync(30, ct))
            lista.Add(ADto(caja, await cajas.TotalesAsync(caja.Id, ct)));
        return lista;
    }

    public async Task<CajaDto> AbrirAsync(AbrirCajaDto datos, int usuarioId, CancellationToken ct)
    {
        if (await cajas.ObtenerAbiertaAsync(ct) is not null)
            throw new ConflictoException("Ya hay una caja abierta. Cerrala antes de abrir otra (RN-07)."); // CP-70

        var caja = new Caja(datos.MontoInicial, usuarioId, DateTime.Now);
        cajas.Agregar(caja);
        await unidadDeTrabajo.GuardarAsync(ct); // el índice único de la base también impide dos cajas abiertas
        return ADto(caja, new TotalesCaja(0, 0, 0, 0));
    }

    public async Task<CajaDto> CerrarAsync(CerrarCajaDto datos, int usuarioId, CancellationToken ct)
    {
        var caja = await cajas.ObtenerAbiertaAsync(ct) ?? throw new ReglaNegocioException("No hay una caja abierta.");
        var totales = await cajas.TotalesAsync(caja.Id, ct);

        caja.Cerrar(totales.EfectivoNeto, datos.EfectivoContado, datos.Comentario, usuarioId, DateTime.Now); // CP-07, CP-78, RN-08
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(caja, totales);
    }

    /// <summary>CU-10 Registrar salida de caja (Cajero o Administrador).</summary>
    public async Task<SalidaCajaDto> RegistrarSalidaAsync(CrearSalidaCajaDto datos, int usuarioId, CancellationToken ct)
    {
        var caja = await cajas.ObtenerAbiertaAsync(ct) ?? throw new ReglaNegocioException("No hay una caja abierta: abrila para registrar salidas (RN-07).");
        var salida = new SalidaCaja(caja, datos.Categoria, datos.Concepto, datos.Importe, usuarioId, DateTime.Now);
        cajas.AgregarSalida(salida);
        await unidadDeTrabajo.GuardarAsync(ct);
        return new SalidaCajaDto(salida.Id, salida.Fecha, salida.Categoria, salida.Concepto, salida.Importe, string.Empty);
    }

    /// <summary>Salidas de la caja abierta (vacío si no hay caja abierta).</summary>
    public async Task<List<SalidaCajaDto>> ListarSalidasAsync(CancellationToken ct)
    {
        var caja = await cajas.ObtenerAbiertaAsync(ct);
        if (caja is null)
            return [];
        return (await cajas.ListarSalidasAsync(caja.Id, ct))
            .Select(s => new SalidaCajaDto(s.Id, s.Fecha, s.Categoria, s.Concepto, s.Importe, s.Usuario?.NombreCompleto ?? string.Empty))
            .ToList();
    }

    private static CajaDto ADto(Caja c, TotalesCaja t) => new(
        c.Id, c.Estado, c.FechaApertura, c.MontoInicial, t.CantidadVentas, t.Efectivo, t.Debito, t.Transferencia,
        c.EfectivoEsperado ?? c.CalcularEfectivoEsperado(t.EfectivoNeto),
        c.FechaCierre, c.EfectivoContado, c.Diferencia, c.Comentario,
        t.Salidas, t.AnulacionesEfectivo, t.Anulaciones, t.CantidadAnuladas);
}

/// <summary>Clientes: búsqueda y alta rápida desde la caja (RN-10, CP-73, CP-77).</summary>
public sealed class ClienteServicio(IClienteRepositorio clientes, IUnidadDeTrabajo unidadDeTrabajo, IDescuentoRepositorio? descuentos = null)
{
    public async Task<List<ClienteDto>> BuscarAsync(string? texto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length < 2)
            return [];
        return (await clientes.BuscarAsync(texto.Trim(), ct)).Select(ADto).ToList();
    }

    public async Task<ClienteDto> CrearAsync(CrearClienteDto datos, CancellationToken ct)
    {
        var cliente = new Cliente(datos.Cedula, datos.Nombre, datos.Apellido, datos.Telefono); // valida la cédula
        cliente.ActualizarContacto(datos.Email, datos.FechaNacimiento);
        cliente.AsignarConvenio(await ConvenioAsync(datos.ConvenioId, ct));
        if (await clientes.ObtenerPorCedulaAsync(cliente.Cedula, ct) is not null)
            throw new ConflictoException("Ya hay un cliente con esa cédula. Buscalo en la lista."); // RN-10

        clientes.Agregar(cliente);
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(cliente);
    }

    /// <summary>CU-13 Gestionar clientes (Administrador).</summary>
    public async Task<List<ClienteDto>> ListarAsync(string? texto, bool incluirInactivos, CancellationToken ct) =>
        (await clientes.ListarAsync(texto, incluirInactivos, ct)).Select(ADto).ToList();

    public async Task<ClienteDto> ActualizarAsync(int id, ActualizarClienteDto datos, CancellationToken ct)
    {
        var cliente = await clientes.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el cliente {id}.");
        cliente.ActualizarDatos(datos.Nombre, datos.Apellido, datos.Telefono);
        cliente.ActualizarContacto(datos.Email, datos.FechaNacimiento);
        cliente.AsignarConvenio(await ConvenioAsync(datos.ConvenioId, ct));
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(cliente);
    }

    public async Task<ClienteDto> CambiarEstadoAsync(int id, bool activo, CancellationToken ct)
    {
        var cliente = await clientes.ObtenerAsync(id, ct) ?? throw new NoEncontradoException($"No existe el cliente {id}.");
        cliente.CambiarEstado(activo); // los clientes no se borran: conservan su historial de compras
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(cliente);
    }

    private async Task<Descuento?> ConvenioAsync(int? convenioId, CancellationToken ct)
    {
        if (convenioId is not { } id)
            return null;
        if (descuentos is null)
            throw new ReglaNegocioException("Los convenios no están disponibles.");
        return await descuentos.ObtenerAsync(id, ct) ?? throw new ReglaNegocioException("El convenio elegido no existe.");
    }

    private static ClienteDto ADto(Cliente c) => new(c.Id, c.Cedula, c.Nombre, c.Apellido, c.Telefono, c.Email, c.FechaNacimiento,
        c.ConvenioId, c.Convenio?.Nombre, c.Convenio?.Porcentaje, c.Activo);
}

/// <summary>CU-25 Configurar datos del comercio.</summary>
public sealed class ComercioServicio(IDatosComercioRepositorio comercio, IUnidadDeTrabajo unidadDeTrabajo)
{
    public async Task<DatosComercioDto> ObtenerAsync(CancellationToken ct) =>
        ADto(await comercio.ObtenerAsync(ct) ?? throw new NoEncontradoException("Faltan los datos del comercio."));

    public async Task<DatosComercioDto> ActualizarAsync(DatosComercioDto datos, CancellationToken ct)
    {
        var actual = await comercio.ObtenerAsync(ct) ?? throw new NoEncontradoException("Faltan los datos del comercio.");
        actual.Actualizar(datos.NombreFantasia, datos.RazonSocial, datos.Rut, datos.Direccion, datos.Telefono, datos.MensajePie); // CP-76
        await unidadDeTrabajo.GuardarAsync(ct);
        return ADto(actual);
    }

    internal static DatosComercioDto ADto(DatosComercio d) =>
        new(d.NombreFantasia, d.RazonSocial, d.Rut, d.Direccion, d.Telefono, d.MensajePie);
}
