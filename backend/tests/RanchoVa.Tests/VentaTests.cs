using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-07 Registrar venta, CU-09 Abrir caja, CU-11 Cerrar caja y CU-25 (RN-01, RN-04, RN-05, RN-07, RN-08, RN-10, RN-19).</summary>
public class VentaTests
{
    private const int CajeroId = 2;
    private static readonly DateTime Ahora = new(2026, 12, 9, 10, 15, 0);

    private readonly Producto _banana = ConId(new Producto("FRU-001", "Banana", 1, UnidadMedida.Kg, 89m, 10m), 1);
    private readonly Producto _agua = ConId(new Producto("BEB-001", "Agua 2 L", 4, UnidadMedida.Unidad, 80m, 6m), 2);
    private readonly Caja _caja = ConId(new Caja(2000m, CajeroId, Ahora.AddHours(-3)), 1);

    public VentaTests()
    {
        _banana.SumarStock(20m);
        _banana.ActualizarCostoReferencia(50m);
        _agua.SumarStock(24m);
    }

    private static T ConId<T>(T entidad, int id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entidad, id);
        return entidad;
    }

    private Dictionary<int, Producto> Productos() => new[] { _banana, _agua }.ToDictionary(p => p.Id);

    private Venta VentaDeEjemplo(Cliente? cliente = null)
    {
        var venta = new Venta(_caja, CajeroId, cliente, Ahora);
        venta.AgregarLinea(_banana, 1.250m);
        venta.AgregarLinea(_agua, 2m);
        return venta;
    }

    [Fact] // CP-71
    public void Venta_en_efectivo_calcula_total_y_vuelto_y_descuenta_stock()
    {
        var venta = VentaDeEjemplo();

        var movimientos = venta.Confirmar(MedioPago.Efectivo, 500m, Productos());

        Assert.Equal(271.25m, venta.Total); // 1,250 × 89 + 2 × 80
        Assert.Equal(228.75m, venta.Vuelto);
        Assert.Equal(18.75m, _banana.StockActual);
        Assert.Equal(22m, _agua.StockActual);
        Assert.Equal(2, movimientos.Count);
        Assert.All(movimientos, m => Assert.True(m.Cantidad < 0));
        Assert.False(venta.ParaRevision);
    }

    [Fact] // CP-72
    public void Efectivo_menor_al_total_no_se_confirma()
    {
        var venta = VentaDeEjemplo();

        Assert.Throws<ReglaNegocioException>(() => venta.Confirmar(MedioPago.Efectivo, 200m, Productos()));
        Assert.Equal(20m, _banana.StockActual); // no tocó el stock
    }

    [Fact] // CP-74
    public void Venta_con_debito_no_tiene_vuelto()
    {
        var venta = VentaDeEjemplo();

        venta.Confirmar(MedioPago.Debito, null, Productos());

        Assert.Equal(MedioPago.Debito, venta.Medio);
        Assert.Null(venta.Entregado);
        Assert.Null(venta.Vuelto);
    }

    [Fact] // CP-02
    public void Venta_sin_stock_suficiente_queda_negativa_y_para_revision()
    {
        var venta = new Venta(_caja, CajeroId, null, Ahora);
        venta.AgregarLinea(_agua, 30m);

        venta.Confirmar(MedioPago.Transferencia, null, Productos());

        Assert.Equal(-6m, _agua.StockActual);
        Assert.True(venta.ParaRevision);
    }

    [Fact] // CP-08
    public void Caja_cerrada_no_admite_ventas()
    {
        _caja.Cerrar(0m, 2000m, null, CajeroId, Ahora);

        Assert.Throws<ReglaNegocioException>(() => new Venta(_caja, CajeroId, null, Ahora));
    }

    [Fact] // RN-04
    public void La_linea_guarda_precio_y_costo_del_momento()
    {
        var venta = VentaDeEjemplo();
        var linea = venta.Lineas.First();

        _banana.ActualizarDatos("Banana", 1, 99m, 10m); // sube el precio después de vender

        Assert.Equal(89m, linea.PrecioUnitario);
        Assert.Equal(50m, linea.CostoUnitario);
        Assert.Equal(111.25m, linea.Importe);
    }

    [Fact] // RN-12
    public void Producto_por_unidad_no_admite_decimales_y_el_inactivo_no_se_vende()
    {
        var venta = new Venta(_caja, CajeroId, null, Ahora);
        Assert.Throws<ReglaNegocioException>(() => venta.AgregarLinea(_agua, 1.5m));

        _banana.Desactivar();
        Assert.Throws<ReglaNegocioException>(() => venta.AgregarLinea(_banana, 1m));
    }

    [Fact]
    public void Venta_sin_productos_no_se_confirma()
    {
        var venta = new Venta(_caja, CajeroId, null, Ahora);

        Assert.Throws<ReglaNegocioException>(() => venta.Confirmar(MedioPago.Efectivo, 100m, Productos()));
    }

    [Fact] // CP-73
    public void Venta_con_cliente_queda_asociada()
    {
        var cliente = ConId(new Cliente("1.234.567-2", "Ana", "Pérez", null), 7);

        var venta = VentaDeEjemplo(cliente);

        Assert.Equal(7, venta.ClienteId);
        Assert.Equal("Ana Pérez", venta.Cliente!.NombreCompleto);
    }

    [Theory] // CP-77
    [InlineData("1.234.567-3")] // verificador incorrecto
    [InlineData("123")]         // muy corta
    [InlineData("12A45672")]    // con letras
    public void Cedula_invalida_es_rechazada(string cedula)
    {
        Assert.Throws<ReglaNegocioException>(() => new Cliente(cedula, "Ana", "Pérez", null));
    }

    [Fact]
    public void Cedula_de_siete_digitos_se_completa_con_cero()
    {
        // 987.654-? : 0·2 + 9·9 + 8·8 + 7·7 + 6·6 + 5·3 + 4·4 = 261 → verificador 9
        var cliente = new Cliente("987.654-9", "Juan", "Gómez", null);

        Assert.Equal("09876549", cliente.Cedula);
    }

    [Fact] // CP-78
    public void Cierre_sin_diferencia()
    {
        _caja.Cerrar(efectivoNeto: 271.25m, efectivoContado: 2271.25m, comentario: null, CajeroId, Ahora);

        Assert.Equal(EstadoCaja.Cerrada, _caja.Estado);
        Assert.Equal(2271.25m, _caja.EfectivoEsperado);
        Assert.Equal(0m, _caja.Diferencia);
    }

    [Fact] // CP-07
    public void Cierre_con_diferencia_exige_comentario()
    {
        Assert.Throws<ReglaNegocioException>(() => _caja.Cerrar(271.25m, 2071.25m, null, CajeroId, Ahora));
        Assert.True(_caja.EstaAbierta);

        _caja.Cerrar(271.25m, 2071.25m, "Faltan $200, se revisa mañana", CajeroId, Ahora);

        Assert.Equal(EstadoCaja.CerradaConDiferencia, _caja.Estado);
        Assert.Equal(-200m, _caja.Diferencia);
    }

    [Fact] // CP-69
    public void Apertura_con_monto_negativo_es_rechazada()
    {
        Assert.Throws<ReglaNegocioException>(() => new Caja(-1m, CajeroId, Ahora));
    }

    [Fact] // CP-76
    public void Datos_del_comercio_con_RUT_invalido_son_rechazados()
    {
        var datos = new DatosComercio("RanchoVa!", "Repetto y Pérez", "020610010012", "Cristóbal Cendán", "099 217 633", null);

        Assert.Throws<ReglaNegocioException>(() =>
            datos.Actualizar("RanchoVa!", "Repetto y Pérez", "020610010013", "Cristóbal Cendán", "099 217 633", null));
        Assert.Equal("020610010012", datos.Rut);
    }
}
