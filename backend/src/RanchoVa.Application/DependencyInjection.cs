using Microsoft.Extensions.DependencyInjection;
using RanchoVa.Application.DatosDePrueba;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAplicacion(this IServiceCollection services)
    {
        services.AddScoped<AutenticacionServicio>();
        services.AddScoped<AdministradorInicialServicio>();
        services.AddScoped<CategoriaServicio>();
        services.AddScoped<ProductoServicio>();
        services.AddScoped<UsuarioServicio>();
        services.AddScoped<ProveedorServicio>();
        services.AddScoped<FacturaProveedorServicio>();
        services.AddScoped<EmpaqueServicio>();
        services.AddScoped<IngresoMercaderiaServicio>();
        services.AddScoped<StockServicio>();
        services.AddScoped<AvisoServicio>();
        services.AddScoped<DescuentoServicio>();
        services.AddScoped<VentaServicio>();
        services.AddScoped<CajaServicio>();
        services.AddScoped<ClienteServicio>();
        services.AddScoped<ComercioServicio>();
        services.AddScoped<DatosDePruebaServicio>();
        services.AddScoped<GeneradorHistorial>();
        services.AddScoped<ReporteServicio>();
        return services;
    }
}
