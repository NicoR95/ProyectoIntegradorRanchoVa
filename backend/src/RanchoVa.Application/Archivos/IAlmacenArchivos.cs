namespace RanchoVa.Application.Archivos;

/// <summary>
/// Dónde se guardan los adjuntos de las facturas de proveedores (CU-22).
/// La aplicación solo conoce la clave que devuelve <see cref="GuardarAsync"/>;
/// la implementación (disco local, nube) queda en Infraestructura.
/// </summary>
public interface IAlmacenArchivos
{
    /// <summary>Guarda el contenido y devuelve la clave con la que se recupera después.</summary>
    Task<string> GuardarAsync(Stream contenido, string extension, CancellationToken ct);

    /// <summary>Abre el archivo para leerlo, o null si no existe.</summary>
    Stream? Abrir(string clave);

    /// <summary>Borra el archivo; si no existe, no hace nada.</summary>
    void Eliminar(string clave);
}
