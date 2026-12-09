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
        services.AddScoped<DatosDePruebaServicio>();
        return services;
    }
}
