using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Descuentos (CU-26, RN-22): promociones por día, cupones y convenios; se aplica el mayor.</summary>
public class DescuentoTests
{
    private static readonly DateTime Martes = new(2026, 12, 22, 10, 0, 0);
    private static readonly DateTime Miercoles = new(2026, 12, 23, 10, 0, 0);

    private static T ConId<T>(T entidad, int id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entidad, id);
        return entidad;
    }

    private readonly Producto _tomate = ConId(new Producto("VER-001", "Tomate", 2, UnidadMedida.Kg, 100m, 5m), 11);
    private readonly Producto _agua = ConId(new Producto("BEB-001", "Agua 2 L", 4, UnidadMedida.Unidad, 80m, 6m), 12);

    private static Descuento Promocion(decimal porcentaje, int? categoriaId = null, DiasSemana dias = DiasSemana.Ninguno) =>
        ConId(new Descuento(TipoDescuento.Promocion, "Martes de verduras", porcentaje, categoriaId, null, dias, null, null, null, null, null, false), 1);

    private static Descuento Convenio(decimal porcentaje) =>
        ConId(new Descuento(TipoDescuento.Convenio, "Gimnasio Vida", porcentaje, null, null, DiasSemana.Ninguno, null, null, null, null, null, false), 2);

    [Fact] // CP-87
    public void La_promocion_rige_solo_los_dias_elegidos()
    {
        var promo = Promocion(15m, categoriaId: 2, dias: DiasSemana.Martes);

        Assert.True(promo.RigeEn(Martes));
        Assert.False(promo.RigeEn(Miercoles));
    }

    [Fact]
    public void La_promocion_de_una_categoria_no_alcanza_a_otra()
    {
        var promo = Promocion(15m, categoriaId: 2);

        Assert.True(promo.AlcanzaA(_tomate));
        Assert.False(promo.AlcanzaA(_agua));
    }

    [Fact] // CP-90: RN-22, se aplica el mayor y no se suman
    public void Entre_varios_descuentos_se_aplica_el_mayor()
    {
        var promo = Promocion(15m, categoriaId: 2);
        var convenio = Convenio(10m);

        Assert.Same(promo, Descuento.ElMejorPara(_tomate, [promo, convenio]));
        Assert.Same(convenio, Descuento.ElMejorPara(_agua, [promo, convenio])); // la promo no alcanza al agua
    }

    [Fact]
    public void La_venta_descuenta_el_porcentaje_de_la_linea()
    {
        var caja = ConId(new Caja(1000m, 1, Martes.AddHours(-2)), 1);
        var venta = new Venta(caja, 1, null, Martes);

        var linea = venta.AgregarLinea(_tomate, 2m, Promocion(15m, categoriaId: 2)); // 2 kg × $100 = $200
        venta.AgregarLinea(_agua, 1m);

        Assert.Equal(30m, linea.ImporteDescuento);
        Assert.Equal(30m, venta.TotalDescuentos);
        Assert.Equal(250m, venta.Total); // 200 − 30 + 80
    }

    [Theory] // CP-86
    [InlineData(0)]
    [InlineData(60)]
    public void Porcentaje_fuera_de_rango_es_rechazado(decimal porcentaje)
    {
        Assert.Throws<ReglaNegocioException>(() => Promocion(porcentaje));
    }

    [Fact]
    public void El_cupon_normaliza_el_codigo_y_controla_los_usos()
    {
        var cupon = new Descuento(TipoDescuento.Cupon, "Navidad", 10m, null, null, DiasSemana.Ninguno, null, null, " navidad-10 ", null, 1, false);

        Assert.Equal("NAVIDAD-10", cupon.Codigo);
        Assert.True(cupon.RigeEn(Martes));
        cupon.RegistrarUso();
        Assert.False(cupon.RigeEn(Martes)); // ya se usó la única vez permitida
    }

    [Fact]
    public void Al_cliente_solo_se_le_asigna_un_convenio()
    {
        var cliente = new Cliente("1.234.567-2", "Ana", "Pérez", null);

        Assert.Throws<ReglaNegocioException>(() => cliente.AsignarConvenio(Promocion(10m)));
        cliente.AsignarConvenio(Convenio(10m));
        Assert.Equal(2, cliente.ConvenioId);
    }
}
