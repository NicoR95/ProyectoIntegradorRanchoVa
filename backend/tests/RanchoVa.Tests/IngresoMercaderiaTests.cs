using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-05 Registrar ingreso de mercadería (RN-02, RN-12, RN-14, RN-15) y de CU-24.</summary>
public class IngresoMercaderiaTests
{
    private const int UsuarioId = 1;
    private static readonly DateTime Hoy = new(2026, 12, 9, 6, 30, 0);

    private readonly Proveedor _puesto = ConId(new Proveedor("Puesto 14 UAM", "210003270017", null), 1);
    private readonly Proveedor _distribuidora = ConId(new Proveedor("Distribuidora del Este", "211234560019", null), 2);

    private readonly Producto _naranja = ConId(new Producto("FRU-003", "Naranja de jugo", 1, UnidadMedida.Kg, 45m, 10m), 10);
    private readonly Producto _tomate = ConId(new Producto("VER-001", "Tomate", 2, UnidadMedida.Kg, 90m, 5m), 11);
    private readonly Producto _agua = ConId(new Producto("BEB-001", "Agua 2 L", 4, UnidadMedida.Unidad, 80m, 6m), 12);

    private readonly TipoEmpaque _cajon = ConId(new TipoEmpaque("Cajón", 60m, cuentaComoBulto: true), 1);
    private readonly TipoEmpaque _plancha = ConId(new TipoEmpaque("Plancha", 30m, cuentaComoBulto: false), 3);

    private readonly RangoEmpaque _rangoNaranja;

    public IngresoMercaderiaTests()
    {
        _rangoNaranja = new RangoEmpaque(_naranja, _cajon.Id, 22m, 24m);
    }

    private static T ConId<T>(T entidad, int id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entidad, id);
        return entidad;
    }

    private IngresoMercaderia CompraEnMercado(decimal tarifaComprador = 40m) =>
        new(_puesto, OrigenIngreso.CompraMercado, Hoy, null, tarifaComprador, null, UsuarioId);

    private Dictionary<int, Producto> Productos() =>
        new[] { _naranja, _tomate, _agua }.ToDictionary(p => p.Id);

    [Fact] // CP-60
    public void Compra_en_el_mercado_suma_flete_y_comprador_al_costo()
    {
        var ingreso = CompraEnMercado(tarifaComprador: 40m);

        var linea = ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 230m, pesoConfirmado: false);
        ingreso.Confirmar(Productos());

        Assert.Equal(8000m, linea.CostoMercaderia);
        Assert.Equal(600m, linea.CostoFlete);      // 10 cajones × $60
        Assert.Equal(400m, linea.CostoComprador);  // 10 bultos × $40
        Assert.Equal(39.13m, linea.CostoUnitario); // 9.000 / 230
        Assert.Equal(230m, _naranja.StockActual);
        Assert.Equal(39.13m, _naranja.CostoReferencia);
        Assert.Equal(9000m, ingreso.Total);
    }

    [Fact] // CP-61
    public void Entrega_del_proveedor_no_lleva_logistica()
    {
        var ingreso = new IngresoMercaderia(_distribuidora, OrigenIngreso.EntregaProveedor, Hoy, null, 40m, null, UsuarioId);

        var linea = ingreso.AgregarLineaDirecta(_agua, 24m, 50m);
        ingreso.Confirmar(Productos());

        Assert.Equal(0m, ingreso.TarifaComprador);
        Assert.Equal(0m, ingreso.TotalLogistica);
        Assert.Equal(50m, linea.CostoUnitario);
        Assert.Equal(24m, _agua.StockActual);
    }

    [Fact] // CP-61: aunque se elija un empaque, en una entrega no se cobra flete ni comprador
    public void Entrega_del_proveedor_por_empaque_tampoco_lleva_logistica()
    {
        var ingreso = new IngresoMercaderia(_distribuidora, OrigenIngreso.EntregaProveedor, Hoy, null, 0m, null, UsuarioId);

        var linea = ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 230m, false);

        Assert.Equal(0m, linea.CostoFlete + linea.CostoComprador);
    }

    [Fact] // CP-62: sin confirmar
    public void Peso_fuera_de_rango_pide_confirmacion()
    {
        var ingreso = CompraEnMercado();

        var ex = Assert.Throws<ReglaNegocioException>(() =>
            ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 200m, pesoConfirmado: false));

        Assert.Contains("fuera del rango", ex.Message);
        Assert.Empty(ingreso.Lineas);
    }

    [Fact] // CP-62: confirmado
    public void Peso_fuera_de_rango_confirmado_se_registra_marcado()
    {
        var ingreso = CompraEnMercado();

        var linea = ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 200m, pesoConfirmado: true);

        Assert.True(linea.FueraDeRango);
    }

    [Fact] // CP-63
    public void La_plancha_paga_flete_pero_no_comprador()
    {
        var ingreso = CompraEnMercado(tarifaComprador: 40m);

        var linea = ingreso.AgregarLineaPorEmpaque(_tomate, _plancha, null, 5, 500m, 55m, false);

        Assert.Equal(150m, linea.CostoFlete); // 5 × $30
        Assert.Equal(0m, linea.CostoComprador);
    }

    [Fact] // CP-64
    public void Factura_de_otro_proveedor_es_rechazada()
    {
        var facturaDeOtro = ConId(new FacturaProveedor(_distribuidora.Id, "A-1", Hoy, null, 1000m), 5);

        Assert.Throws<ReglaNegocioException>(() =>
            new IngresoMercaderia(_puesto, OrigenIngreso.CompraMercado, Hoy, facturaDeOtro, 40m, null, UsuarioId));
    }

    [Fact] // CP-65
    public void Dos_lineas_del_mismo_producto_promedian_el_costo()
    {
        var ingreso = CompraEnMercado(tarifaComprador: 0m);
        var sinFlete = ConId(new TipoEmpaque("Bolsa chica", 0m, false), 5);

        ingreso.AgregarLineaPorEmpaque(_naranja, sinFlete, null, 1, 400m, 10m, false); // $40 por kg
        ingreso.AgregarLineaPorEmpaque(_naranja, sinFlete, null, 1, 1500m, 30m, false); // $50 por kg
        ingreso.Confirmar(Productos());

        Assert.Equal(47.50m, _naranja.CostoReferencia); // (400 + 1.500) / 40 kg
        Assert.Equal(40m, _naranja.StockActual);
    }

    [Fact] // CP-66 y CP-28
    public void Confirmar_genera_un_movimiento_por_linea_con_el_stock_resultante()
    {
        var ingreso = CompraEnMercado();
        ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 230m, false);
        ingreso.AgregarLineaPorEmpaque(_tomate, _plancha, null, 5, 500m, 55m, false);

        var movimientos = ingreso.Confirmar(Productos());

        Assert.Equal(2, movimientos.Count);
        Assert.All(movimientos, m => Assert.Equal(TipoMovimiento.Ingreso, m.Tipo));
        Assert.Equal(230m, movimientos.Single(m => m.ProductoId == _naranja.Id).StockResultante);
        Assert.Equal(55m, movimientos.Single(m => m.ProductoId == _tomate.Id).StockResultante);
    }

    [Fact] // CP-29: si una línea falla, no se toca el stock de ninguna
    public void Una_linea_invalida_no_deja_cambios()
    {
        var ingreso = CompraEnMercado();
        ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 230m, false);

        Assert.Throws<ReglaNegocioException>(() => ingreso.AgregarLineaDirecta(_agua, 2.5m, 50m));

        // El servicio no llega a confirmar ni a guardar: el stock queda igual.
        Assert.Equal(0m, _naranja.StockActual);
        Assert.Null(_naranja.CostoReferencia);
    }

    [Fact] // CP-30
    public void Cantidad_con_decimales_en_producto_por_unidad_es_rechazada()
    {
        var ingreso = new IngresoMercaderia(_distribuidora, OrigenIngreso.EntregaProveedor, Hoy, null, 0m, null, UsuarioId);

        Assert.Throws<ReglaNegocioException>(() => ingreso.AgregarLineaDirecta(_agua, 2.5m, 50m));
    }

    [Fact]
    public void Producto_inactivo_no_admite_ingresos()
    {
        _agua.Desactivar();
        var ingreso = new IngresoMercaderia(_distribuidora, OrigenIngreso.EntregaProveedor, Hoy, null, 0m, null, UsuarioId);

        Assert.Throws<ReglaNegocioException>(() => ingreso.AgregarLineaDirecta(_agua, 24m, 50m));
    }

    [Fact]
    public void Ingreso_sin_lineas_no_se_confirma()
    {
        Assert.Throws<ReglaNegocioException>(() => CompraEnMercado().Confirmar(Productos()));
    }

    [Fact] // CP-67
    public void Rango_con_minimo_mayor_que_maximo_es_rechazado()
    {
        Assert.Throws<ReglaNegocioException>(() => new RangoEmpaque(_naranja, _cajon.Id, 24m, 22m));
    }

    [Fact]
    public void Producto_por_unidad_no_admite_rango_de_peso()
    {
        Assert.Throws<ReglaNegocioException>(() => new RangoEmpaque(_agua, _cajon.Id, 1m, 2m));
    }

    [Fact] // CP-68
    public void Cambiar_la_tarifa_no_altera_los_ingresos_registrados()
    {
        var ingreso = CompraEnMercado();
        var linea = ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 230m, false);

        _cajon.Actualizar("Cajón", 90m, true);

        Assert.Equal(60m, linea.TarifaFleteAplicada);
        Assert.Equal(600m, linea.CostoFlete);
    }

    [Fact]
    public void El_rango_propone_el_peso_promedio()
    {
        Assert.Equal(23m, _rangoNaranja.PesoPromedio);
    }

    // ---------- RN-21: recepción del Cajero sin costos ----------

    [Fact] // CP-81
    public void Recepcion_del_cajero_suma_stock_pero_deja_los_costos_pendientes()
    {
        var ingreso = CompraEnMercado(tarifaComprador: 0m);

        var linea = ingreso.AgregarLineaRecepcion(_naranja, _cajon, _rangoNaranja, 10, 230m, pesoConfirmado: false);
        ingreso.Confirmar(Productos());

        Assert.Equal(EstadoIngreso.CostosPendientes, ingreso.Estado);
        Assert.Equal(230m, _naranja.StockActual);
        Assert.Null(_naranja.CostoReferencia); // RN-02 se aplica recién al completar los costos
        Assert.Equal(0m, linea.CostoUnitario);
        Assert.True(ingreso.FacturaPendiente);
    }

    [Fact] // CP-82
    public void Al_completar_los_costos_se_calcula_la_logistica_y_el_costo_de_referencia()
    {
        var ingreso = CompraEnMercado(tarifaComprador: 0m);
        var linea = ingreso.AgregarLineaRecepcion(_naranja, _cajon, _rangoNaranja, 10, 230m, pesoConfirmado: false);
        ingreso.Confirmar(Productos());

        ingreso.CompletarCostos(new Dictionary<int, decimal> { [linea.Id] = 800m }, 40m,
            new Dictionary<int, TipoEmpaque> { [_cajon.Id] = _cajon }, Productos());

        Assert.Equal(EstadoIngreso.Completo, ingreso.Estado);
        Assert.Equal(39.13m, linea.CostoUnitario); // (8.000 + 600 + 400) / 230
        Assert.Equal(39.13m, _naranja.CostoReferencia);
        Assert.Equal(230m, _naranja.StockActual);  // el stock no vuelve a sumarse
    }

    [Fact]
    public void La_recepcion_tambien_controla_el_rango_de_peso()
    {
        var ingreso = CompraEnMercado();

        Assert.Throws<ReglaNegocioException>(() =>
            ingreso.AgregarLineaRecepcion(_naranja, _cajon, _rangoNaranja, 10, 300m, pesoConfirmado: false)); // 30 kg por cajón
    }

    [Fact]
    public void Marcar_sin_factura_saca_el_ingreso_de_pendientes()
    {
        var ingreso = CompraEnMercado();
        ingreso.AgregarLineaDirecta(_agua, 24m, 50m);

        ingreso.MarcarSinFactura();

        Assert.False(ingreso.FacturaPendiente);
    }

    [Fact] // CP-85
    public void Ingreso_del_cajero_con_precios_queda_pendiente_sin_tocar_el_costo_de_referencia()
    {
        var ingreso = CompraEnMercado(tarifaComprador: 0m);
        ingreso.DejarPendienteDeConfirmacion();

        var linea = ingreso.AgregarLineaPorEmpaque(_naranja, _cajon, _rangoNaranja, 10, 800m, 230m, pesoConfirmado: false);
        ingreso.Confirmar(Productos());

        Assert.Equal(EstadoIngreso.CostosPendientes, ingreso.Estado);
        Assert.Equal(230m, _naranja.StockActual);
        Assert.Null(_naranja.CostoReferencia);

        // El Administrador revisa, agrega la tarifa del comprador y confirma.
        ingreso.CompletarCostos(new Dictionary<int, decimal> { [linea.Id] = 800m }, 40m,
            new Dictionary<int, TipoEmpaque> { [_cajon.Id] = _cajon }, Productos());

        Assert.Equal(EstadoIngreso.Completo, ingreso.Estado);
        Assert.Equal(39.13m, _naranja.CostoReferencia);
    }
}
