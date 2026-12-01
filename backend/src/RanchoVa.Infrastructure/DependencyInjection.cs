using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RanchoVa.Application.Persistencia;
using RanchoVa.Infrastructure.Persistencia;

namespace RanchoVa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfraestructura(this IServiceCollection services, IConfiguration configuration)
    {
        var cadena = configuration.GetConnectionString("RanchoVa")
            ?? throw new InvalidOperationException("Falta la cadena de conexión «RanchoVa» en appsettings.");

        services.AddDbContext<RanchoVaDbContext>(o => o.UseSqlServer(cadena));
        services.AddScoped<IUnidadDeTrabajo>(sp => sp.GetRequiredService<RanchoVaDbContext>());
        services.AddScoped<ICategoriaRepositorio, CategoriaRepositorio>();
        services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        return services;
    }
}
