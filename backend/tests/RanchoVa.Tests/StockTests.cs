using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Reglas de la merma (CU-06), el ajuste (CU-18) y el peso promedio por pieza (RN-16).</summary>
public class StockTests
{
    private static readonly DateTime Ahora = new(2026, 12, 18, 9, 0, 0);

    private static Producto Banana(decimal stock = 10m)
    {
        var p = new Producto("FRU-001", "Banana", 1, UnidadMedida.Kg, 70m, 5m);
        if (stock > 0) p.SumarStock(stock);
        return p;
    }

    private static Producto Agua(decimal stock = 12m)
    {
        var p = new Producto("BEB-001", "Agua 2 L", 4, UnidadMedida.Unidad, 80m, 6m);
        if (stock > 0) p.SumarStock(stock);
        return p;
    }

    // ---------- CU-06 Registrar merma ----------

    [Fact] // CP-31
    public void Merma_de_medio_kilo_descuenta_stock_y_genera_movimiento()
    {
        var banana = Banana();

        var mov = banana.RegistrarMerma(0.5m, null, TurnoReposicion.Apertura, MotivoMerma.Deterioro, null, 1, Ahora);

        Assert.Equal(9.5m, banana.StockActual);
        Assert.Equal(TipoMovimiento.Merma, mov.Tipo);
        Assert.Equal(-0.5m, mov.Cantidad);
        Assert.Equal(9.5m, mov.StockResultante);
        Assert.Equal(TurnoReposicion.Apertura, mov.Turno);
        Assert.Equal(MotivoMerma.Deterioro, mov.Motivo);
    }

    [Fact] // CP-32: motivo «Otro» sin explicar
    public void Merma_con_motivo_otro_sin_comentario_no_se_confirma()
    {
        var banana = Banana();

        Assert.Throws<ReglaNegocioException>(() =>
            banana.RegistrarMerma(0.5m, null, TurnoReposicion.Cierre, MotivoMerma.Otro, "  ", 1, Ahora));
        Assert.Equal(10m, banana.StockActual);
    }

    [Fact] // CP-32: sin motivo
    public void Merma_sin_motivo_no_se_confirma()
    {
        var banana = Banana();

        Assert.Throws<ReglaNegocioException>(() =>
            banana.RegistrarMerma(0.5m, null, TurnoReposicion.Cierre, (MotivoMerma)0, null, 1, Ahora));
        Assert.Equal(10m, banana.StockActual);
    }

    [Fact] // CP-33
    public void Merma_con_decimales_en_producto_por_unidad_es_rechazada()
    {
        var agua = Agua();

        Assert.Throws<ReglaNegocioException>(() =>
            agua.RegistrarMerma(1.2m, null, TurnoReposicion.MediaTarde, MotivoMerma.Rotura, null, 1, Ahora));
        Assert.Equal(12m, agua.StockActual);
    }

    [Fact] // RN-16
    public void Merma_en_piezas_se_convierte_a_kilos_con_el_peso_promedio()
    {
        var banana = Banana();
        banana.DefinirPesoPromedioPieza(0.18m);

        var mov = banana.RegistrarMerma(null, 5, TurnoReposicion.Apertura, MotivoMerma.Deterioro, null, 1, Ahora);

        Assert.Equal(-0.9m, mov.Cantidad); // 5 × 0,18 kg
        Assert.Equal(5, mov.Piezas);
        Assert.Equal(9.1m, banana.StockActual);
    }

    [Fact]
    public void Merma_en_piezas_sin_peso_promedio_es_rechazada()
    {
        var banana = Banana();

        Assert.Throws<ReglaNegocioException>(() =>
            banana.RegistrarMerma(null, 5, TurnoReposicion.Apertura, MotivoMerma.Deterioro, null, 1, Ahora));
    }

    [Fact]
    public void Peso_promedio_por_pieza_solo_en_productos_por_kilo()
    {
        Assert.Throws<ReglaNegocioException>(() => Agua().DefinirPesoPromedioPieza(0.5m));
    }

    [Fact]
    public void Producto_desactivado_no_admite_merma()
    {
        var banana = Banana();
        banana.Desactivar();

        Assert.Throws<ReglaNegocioException>(() =>
            banana.RegistrarMerma(1m, null, TurnoReposicion.Cierre, MotivoMerma.Deterioro, null, 1, Ahora));
    }

    // ---------- CU-18 Registrar ajuste de inventario ----------

    [Fact] // CP-34
    public void Ajuste_registra_la_diferencia_entre_lo_contado_y_lo_registrado()
    {
        var banana = Banana(10m);

        var mov = banana.AjustarStock(8m, "Conteo semanal", 1, Ahora);

        Assert.NotNull(mov);
        Assert.Equal(TipoMovimiento.Ajuste, mov!.Tipo);
        Assert.Equal(-2m, mov.Cantidad);
        Assert.Equal(8m, banana.StockActual);
    }

    [Fact] // CP-36
    public void Ajuste_con_lo_mismo_que_lo_registrado_no_genera_movimiento()
    {
        var banana = Banana(10m);

        Assert.Null(banana.AjustarStock(10m, "Conteo semanal", 1, Ahora));
        Assert.Equal(10m, banana.StockActual);
    }

    [Fact] // RN-09
    public void Ajuste_sin_motivo_es_rechazado()
    {
        Assert.Throws<ReglaNegocioException>(() => Banana().AjustarStock(8m, "", 1, Ahora));
    }
}
