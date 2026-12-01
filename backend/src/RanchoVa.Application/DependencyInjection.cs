using Microsoft.Extensions.DependencyInjection;
using RanchoVa.Application.Servicios;

namespace RanchoVa.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAplicacion(this IServiceCollection services)
    {
        services.AddScoped<SesionServicio>();
        services.AddScoped<CategoriaServicio>();
        services.AddScoped<ProductoServicio>();
        return services;
    }
}
