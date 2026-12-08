using RanchoVa.Application.Persistencia;
using RanchoVa.Application.Seguridad;
using RanchoVa.Domain;
using RanchoVa.Domain.Entidades;

namespace RanchoVa.Application.DatosDePrueba;

/// <summary>
/// Precarga de datos para desarrollo y demostraciones. Solo se ejecuta en el entorno Development
/// (ver appsettings.Development.json). Es idempotente: no duplica lo que ya existe.
/// </summary>
public sealed class DatosDePruebaServicio(
    IProductoRepositorio productos,
    IUsuarioRepositorio usuarios,
    IHasherContrasenas hasher,
    IUnidadDeTrabajo unidadDeTrabajo)
{
    public const string UsuarioCajero = "cajero";

    /// <summary>Agrega los productos del catálogo de ejemplo cuyo código todavía no existe. Devuelve cuántos agregó.</summary>
    public async Task<int> CargarCatalogoAsync(CancellationToken ct)
    {
        var agregados = 0;
        foreach (var item in CatalogoDePrueba.Productos)
        {
            if (await productos.ExisteCodigoAsync(item.Codigo, null, ct))
                continue;

            productos.Agregar(item.Crear());
            agregados++;
        }

        if (agregados > 0)
            await unidadDeTrabajo.GuardarAsync(ct);

        return agregados;
    }

    /// <summary>Crea el usuario «cajero» (rol Cajero) con contraseña temporal, para probar CP-15. Si ya existe, devuelve null.</summary>
    public async Task<string?> CrearCajeroAsync(CancellationToken ct)
    {
        if (await usuarios.ObtenerPorNombreUsuarioAsync(UsuarioCajero, ct) is not null)
            return null;

        var temporal = GeneradorContrasenaTemporal.Generar();
        usuarios.Agregar(new Usuario(UsuarioCajero, "Cajero de prueba", Rol.Cajero, hasher.Generar(temporal)));
        await unidadDeTrabajo.GuardarAsync(ct);
        return temporal;
    }
}
