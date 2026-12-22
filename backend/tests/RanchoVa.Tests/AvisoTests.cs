using RanchoVa.Domain;
using RanchoVa.Domain.Comun;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Tests;

/// <summary>Canal interno (RF-16): avisos, tareas y cambios de precio.</summary>
public class AvisoTests
{
    private static readonly DateTime Ahora = new(2026, 12, 20, 9, 0, 0);

    [Fact] // CP-83
    public void El_cambio_de_precio_genera_un_aviso_con_el_precio_anterior()
    {
        var banana = new Producto("FRU-001", "Banana", 1, UnidadMedida.Kg, 80m, 5m);

        var aviso = Aviso.CambioDePrecio(banana, 70m, 1, Ahora);

        Assert.Equal(TipoAviso.CambioPrecio, aviso.Tipo);
        Assert.Contains("Banana sube a $80", aviso.Titulo);
        Assert.Contains("70", aviso.Texto);
    }

    [Fact] // CP-84
    public void El_cajero_marca_la_tarea_como_hecha()
    {
        var tarea = new Aviso(TipoAviso.Tarea, "Limpiar la heladera", null, false, new DateOnly(2026, 12, 21), 1, Ahora);

        tarea.Completar(2, Ahora.AddHours(3));

        Assert.True(tarea.Completado);
        Assert.Equal(2, tarea.CompletadoPorId);
    }

    [Fact]
    public void Una_nota_no_se_marca_como_hecha()
    {
        var nota = new Aviso(TipoAviso.Nota, "Mañana abrimos a las 9", null, true, null, 1, Ahora);

        Assert.Throws<ReglaNegocioException>(() => nota.Completar(2, Ahora));
        Assert.Null(nota.VenceEl);
    }

    [Fact]
    public void Aviso_sin_titulo_es_rechazado()
    {
        Assert.Throws<ReglaNegocioException>(() => new Aviso(TipoAviso.Novedad, "  ", "texto", false, null, 1, Ahora));
    }
}
