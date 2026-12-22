using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Pruebas de CU-08 Anular venta y CU-10 Registrar salida de caja (RN-06, RN-07, RN-08).</summary>
public class AnulacionSalidaTests
{
    private const int CajeroId = 2;
    private const int AdminId = 1;
    private static readonly DateTime Ahora = new(2026, 12, 21, 10, 0, 0);

    private readonly Producto _banana = ConId(new Producto("FRU-001", "Banana", 1, UnidadMedida.Kg, 89m, 10m), 1);
    private readonly Producto _agua = ConId(new Producto("BEB-001", "Agua 2 L", 4, UnidadMedida.Unidad, 80m, 6m), 2);
    private readonly Caja _caja = ConId(new Caja(2000m, CajeroId, Ahora.AddHours(-3)), 1);

    public AnulacionSalidaTests()
    {
        _banana.SumarStock(20m);
        _agua.SumarStock(24m);
    }

    private static T ConId<T>(T entidad, int id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entidad, id);
        return entidad;
    }

    private Venta VentaConfirmada()
    {
        var venta = ConId(new Venta(_caja, CajeroId, null, Ahora.AddMinutes(-30)), 15);
        venta.AgregarLinea(_banana, 1.250m);
        venta.AgregarLinea(_agua, 2m);
        venta.Confirmar(MedioPago.Efectivo, 300m, new[] { _banana, _agua }.ToDictionary(p => p.Id));
        return venta;
    }

    [Fact] // CP-06
    public void Anular_repone_el_stock_y_registra_motivo_usuario_y_caja()
    {
        var venta = VentaConfirmada();
        Assert.Equal(18.75m, _banana.StockActual);

        var movimientos = venta.Anular(_caja, AdminId, "  Cobro duplicado  ", Ahora);

        Assert.Equal(EstadoVenta.Anulada, venta.Estado);
        Assert.Equal("Cobro duplicado", venta.MotivoAnulacion);
        Assert.Equal(AdminId, venta.UsuarioAnulacionId);
        Assert.Equal(_caja.Id, venta.CajaAnulacionId);
        Assert.Equal(Ahora, venta.FechaAnulacion);
        Assert.Equal(20m, _banana.StockActual);
        Assert.Equal(24m, _agua.StockActual);
        Assert.Equal(2, movimientos.Count);
        Assert.All(movimientos, m => Assert.Equal(TipoMovimiento.AnulacionVenta, m.Tipo));
        Assert.All(movimientos, m => Assert.True(m.Cantidad > 0));
    }

    [Theory] // RN-06
    [InlineData(null)]
    [InlineData("   ")]
    public void Anular_sin_motivo_no_se_permite(string? motivo)
    {
        var venta = VentaConfirmada();

        Assert.Throws<ReglaNegocioException>(() => venta.Anular(_caja, AdminId, motivo, Ahora));
        Assert.Equal(EstadoVenta.Confirmada, venta.Estado);
        Assert.Equal(18.75m, _banana.StockActual);
    }

    [Fact]
    public void Una_venta_anulada_no_se_anula_dos_veces()
    {
        var venta = VentaConfirmada();
        venta.Anular(_caja, AdminId, "Error de carga", Ahora);

        Assert.Throws<ReglaNegocioException>(() => venta.Anular(_caja, AdminId, "Otra vez", Ahora));
        Assert.Equal(20m, _banana.StockActual); // no repuso de nuevo
    }

    [Fact] // RN-06: el importe sale de la caja abierta
    public void Anular_con_la_caja_cerrada_no_se_permite()
    {
        var venta = VentaConfirmada();
        _caja.Cerrar(0m, 2000m, null, CajeroId, Ahora);

        Assert.Throws<ReglaNegocioException>(() => venta.Anular(_caja, AdminId, "Error", Ahora));
    }

    [Fact] // CU-10
    public void Salida_de_caja_valida_concepto_e_importe()
    {
        var salida = new SalidaCaja(_caja, CategoriaSalida.PagoProveedor, " Pago a Puesto 14 ", 1500m, CajeroId, Ahora);

        Assert.Equal("Pago a Puesto 14", salida.Concepto);
        Assert.Equal(1500m, salida.Importe);
        Assert.Throws<ReglaNegocioException>(() => new SalidaCaja(_caja, CategoriaSalida.Gasto, "", 100m, CajeroId, Ahora));
        Assert.Throws<ReglaNegocioException>(() => new SalidaCaja(_caja, CategoriaSalida.Gasto, "Hielo", 0m, CajeroId, Ahora));
        Assert.Throws<ReglaNegocioException>(() => new SalidaCaja(_caja, CategoriaSalida.Gasto, "Hielo", 10.555m, CajeroId, Ahora));
    }

    [Fact] // RN-07
    public void Salida_con_la_caja_cerrada_no_se_permite()
    {
        _caja.Cerrar(0m, 2000m, null, CajeroId, Ahora);

        Assert.Throws<ReglaNegocioException>(() => new SalidaCaja(_caja, CategoriaSalida.Retiro, "Retiro", 500m, CajeroId, Ahora));
    }

    [Fact] // RN-08
    public void Arqueo_descuenta_salidas_y_anulaciones_en_efectivo()
    {
        // 2000 inicial + 5000 ventas en efectivo − 1500 salidas − 271,25 anulada en efectivo
        var totales = new RanchoVa.Application.Persistencia.TotalesCaja(10, 5000m, 800m, 0m, 1500m, 271.25m, 271.25m, 1);

        Assert.Equal(5228.75m, _caja.CalcularEfectivoEsperado(totales.EfectivoNeto));
    }
}
