using Microsoft.EntityFrameworkCore;
using RanchoVa.Infrastructure.Persistencia;

namespace RanchoVa.Api.Inicializacion;

public static class MigracionesBase
{
    /// <summary>
    /// En el servidor (Docker) la API aplica sola las migraciones pendientes al arrancar,
    /// si «BaseDeDatos:AplicarMigraciones» está en true. En la PC de desarrollo se sigue usando
    /// «dotnet ef database update». Reintenta mientras el contenedor de SQL Server termina de iniciar.
    /// </summary>
    public static async Task AplicarMigracionesAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("BaseDeDatos:AplicarMigraciones"))
            return;

        for (var intento = 1; ; intento++)
        {
            try
            {
                await using var alcance = app.Services.CreateAsyncScope();
                var db = alcance.ServiceProvider.GetRequiredService<RanchoVaDbContext>();
                var pendientes = (await db.Database.GetPendingMigrationsAsync()).ToList();
                if (pendientes.Count > 0)
                {
                    app.Logger.LogInformation("Aplicando {Cantidad} migraciones: {Lista}", pendientes.Count, string.Join(", ", pendientes));
                    await db.Database.MigrateAsync();
                }
                app.Logger.LogInformation("Base de datos al día.");
                return;
            }
            catch (Exception ex) when (intento < 12)
            {
                app.Logger.LogWarning("La base todavía no responde (intento {Intento}/12): {Motivo}", intento, ex.GetBaseException().Message);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }
    }
}
