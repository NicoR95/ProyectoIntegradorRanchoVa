using System.Globalization;
using RanchoVa.Domain.Comun;

namespace RanchoVa.Domain.Entidades;

/// <summary>
/// Aviso del canal interno (RF-16): el Administrador deja notas, tareas y novedades para el mostrador,
/// y el sistema avisa solo cuando cambia un precio de venta. El Cajero marca las tareas como hechas.
/// Los avisos no se borran: se archivan.
/// </summary>
public class Aviso
{
    public const int LargoMaximoTitulo = 120;
    public const int LargoMaximoTexto = 1000;

    public int Id { get; private set; }
    public TipoAviso Tipo { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string? Texto { get; private set; }

    /// <summary>Los avisos fijados se muestran primero y no desaparecen con el tiempo.</summary>
    public bool Fijado { get; private set; }

    public DateTime Fecha { get; private set; }
    public int? AutorId { get; private set; }

    /// <summary>Solo tareas: fecha límite opcional.</summary>
    public DateOnly? VenceEl { get; private set; }

    public bool Completado { get; private set; }
    public int? CompletadoPorId { get; private set; }
    public DateTime? CompletadoEn { get; private set; }

    public bool Archivado { get; private set; }

    private Aviso() { } // Requerido por EF Core

    public Aviso(TipoAviso tipo, string titulo, string? texto, bool fijado, DateOnly? venceEl, int? autorId, DateTime fecha)
    {
        if (!Enum.IsDefined(tipo))
            throw new ReglaNegocioException("Elegí el tipo de aviso.");
        if (string.IsNullOrWhiteSpace(titulo))
            throw new ReglaNegocioException("El aviso necesita un título.");
        titulo = titulo.Trim();
        if (titulo.Length > LargoMaximoTitulo)
            throw new ReglaNegocioException($"El título admite hasta {LargoMaximoTitulo} caracteres.");
        texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        if (texto is not null && texto.Length > LargoMaximoTexto)
            throw new ReglaNegocioException($"El texto admite hasta {LargoMaximoTexto} caracteres.");

        Tipo = tipo;
        Titulo = titulo;
        Texto = texto;
        Fijado = fijado;
        VenceEl = tipo == TipoAviso.Tarea ? venceEl : null;
        AutorId = autorId;
        Fecha = fecha;
    }

    private static readonly CultureInfo Uruguay = CultureInfo.GetCultureInfo("es-UY");

    /// <summary>Aviso automático cuando cambia el precio de venta de un producto.</summary>
    public static Aviso CambioDePrecio(Producto producto, decimal precioAnterior, int? autorId, DateTime fecha)
    {
        var unidad = producto.Unidad == UnidadMedida.Kg ? "por kg" : "c/u";
        var sube = producto.PrecioVenta > precioAnterior ? "sube" : "baja";
        return new Aviso(TipoAviso.CambioPrecio,
            $"{producto.Nombre} {sube} a ${producto.PrecioVenta.ToString("N2", Uruguay)} {unidad}",
            $"Antes: ${precioAnterior.ToString("N2", Uruguay)} {unidad}.", false, null, autorId, fecha);
    }

    public void Completar(int usuarioId, DateTime fecha)
    {
        if (Tipo != TipoAviso.Tarea)
            throw new ReglaNegocioException("Solo las tareas se marcan como hechas.");
        Completado = true;
        CompletadoPorId = usuarioId;
        CompletadoEn = fecha;
    }

    public void Reabrir()
    {
        Completado = false;
        CompletadoPorId = null;
        CompletadoEn = null;
    }

    public void CambiarFijado(bool fijado) => Fijado = fijado;

    public void Archivar() => Archivado = true;
}
