using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RanchoVa.Application.Archivos;
using RanchoVa.Application.Persistencia;
using RanchoVa.Infrastructure.Archivos;
using RanchoVa.Application.Seguridad;
using RanchoVa.Infrastructure.Persistencia;
using RanchoVa.Infrastructure.Seguridad;

namespace RanchoVa.Infrastructure;

public static class DependencyInjection
{
    /// <param name="carpetaRaiz">Carpeta de la API; los adjuntos se guardan en «Archivos» dentro de ella, salvo que se configure Archivos:Carpeta.</param>
    public static IServiceCollection AddInfraestructura(this IServiceCollection services, IConfiguration configuration, string carpetaRaiz)
    {
        var cadena = configuration.GetConnectionString("RanchoVa")
            ?? throw new InvalidOperationException("Falta la cadena de conexión «RanchoVa» en appsettings.");

        services.AddDbContext<RanchoVaDbContext>(o => o.UseSqlServer(cadena));
        services.AddScoped<IUnidadDeTrabajo>(sp => sp.GetRequiredService<RanchoVaDbContext>());
        services.AddScoped<ICategoriaRepositorio, CategoriaRepositorio>();
        services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IProveedorRepositorio, ProveedorRepositorio>();
        services.AddScoped<IFacturaProveedorRepositorio, FacturaProveedorRepositorio>();
        services.AddScoped<ITipoEmpaqueRepositorio, TipoEmpaqueRepositorio>();
        services.AddScoped<IRangoEmpaqueRepositorio, RangoEmpaqueRepositorio>();
        services.AddScoped<IIngresoMercaderiaRepositorio, IngresoMercaderiaRepositorio>();
        services.AddScoped<IMovimientoStockRepositorio, MovimientoStockRepositorio>();
        services.AddScoped<IAvisoRepositorio, AvisoRepositorio>();
        services.AddScoped<IDescuentoRepositorio, DescuentoRepositorio>();
        services.AddScoped<IDatosComercioRepositorio, DatosComercioRepositorio>();
        services.AddScoped<IClienteRepositorio, ClienteRepositorio>();
        services.AddScoped<ICajaRepositorio, CajaRepositorio>();
        services.AddScoped<IVentaRepositorio, VentaRepositorio>();

        // Adjuntos de las facturas de proveedores (CU-22)
        var carpetaArchivos = Path.Combine(carpetaRaiz, configuration["Archivos:Carpeta"] ?? "Archivos");
        services.AddSingleton<IAlmacenArchivos>(new AlmacenArchivosLocal(carpetaArchivos));
        services.AddSingleton<IHasherContrasenas, HasherContrasenasPbkdf2>();
        return services;
    }
}
