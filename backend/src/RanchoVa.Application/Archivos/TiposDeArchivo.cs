namespace RanchoVa.Application.Archivos;

/// <summary>
/// Tipos de archivo aceptados como comprobante de una factura: fotos JPG o PNG y PDF (CU-22, CP-53).
/// El tipo se reconoce por los primeros bytes del contenido ("firma"), no por la extensión,
/// para que un archivo renombrado (por ejemplo un .docx llamado .pdf) no pase.
/// </summary>
public static class TiposDeArchivo
{
    /// <summary>5 MB. Es constante porque el controlador la usa para limitar el tamaño de la solicitud.</summary>
    public const long TamanoMaximo = 5 * 1024 * 1024;

    public sealed record TipoArchivo(string Extension, string Tipo);

    private static readonly (byte[] Firma, TipoArchivo Tipo)[] Firmas =
    [
        ([0xFF, 0xD8, 0xFF], new TipoArchivo(".jpg", "image/jpeg")),
        ([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], new TipoArchivo(".png", "image/png")),
        ("%PDF-"u8.ToArray(), new TipoArchivo(".pdf", "application/pdf")),
    ];

    /// <summary>Devuelve el tipo según los primeros bytes, o null si no es JPG, PNG ni PDF.</summary>
    public static TipoArchivo? Detectar(ReadOnlySpan<byte> inicio)
    {
        foreach (var (firma, tipo) in Firmas)
            if (inicio.StartsWith(firma))
                return tipo;
        return null;
    }
}
