using RanchoVa.Application.Archivos;

namespace RanchoVa.Infrastructure.Archivos;

/// <summary>
/// Guarda los adjuntos de las facturas en una carpeta del servidor (CU-22).
/// La clave es "año-mes/guid.ext": el nombre lo genera el sistema, nunca el que manda el usuario.
/// </summary>
internal sealed class AlmacenArchivosLocal(string carpetaRaiz) : IAlmacenArchivos
{
    private readonly string _raiz = Path.GetFullPath(carpetaRaiz);

    public async Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct)
    {
        var clave = $"{DateTime.Now:yyyy-MM}/{Guid.NewGuid():N}{extension}";
        var ruta = RutaDe(clave);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);

        await using var archivo = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write);
        await contenido.CopyToAsync(archivo, ct);
        return clave;
    }

    public Stream? Abrir(string clave)
    {
        var ruta = RutaDe(clave);
        return File.Exists(ruta) ? new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
    }

    public void Eliminar(string clave)
    {
        var ruta = RutaDe(clave);
        if (File.Exists(ruta))
            File.Delete(ruta);
    }

    // Evita que una clave con ".." o una ruta absoluta apunte fuera de la carpeta de adjuntos.
    private string RutaDe(string clave)
    {
        var ruta = Path.GetFullPath(Path.Combine(_raiz, clave));
        if (!ruta.StartsWith(_raiz + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Clave de archivo inválida.");
        return ruta;
    }
}
