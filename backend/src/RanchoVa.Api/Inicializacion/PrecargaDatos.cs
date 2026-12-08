using RanchoVa.Application.DatosDePrueba;

namespace RanchoVa.Api.Inicializacion;

public static class PrecargaDatos
{
    /// <summary>
    /// Solo en Development y con «DatosDePrueba:Cargar» en true (appsettings.Development.json):
    /// carga el catálogo de ejemplo y el usuario «cajero». Nunca se ejecuta en producción.
    /// </summary>
    public static async Task CargarDatosDePruebaAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("DatosDePrueba:Cargar"))
            return;

        try
        {
            await using var alcance = app.Services.CreateAsyncScope();
            var servicio = alcance.ServiceProvider.GetRequiredService<DatosDePruebaServicio>();

            var productos = await servicio.CargarCatalogoAsync(CancellationToken.None);
            if (productos > 0)
                app.Logger.LogInformation("Datos de prueba: se cargaron {Cantidad} productos de ejemplo.", productos);

            var temporal = await servicio.CrearCajeroAsync(CancellationToken.None);
            if (temporal is not null)
            {
                app.Logger.LogWarning(
                    "Datos de prueba: se creó el usuario «{Usuario}» (rol Cajero). Contraseña temporal: {Temporal}",
                    DatosDePruebaServicio.UsuarioCajero, temporal);
            }
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning("No se pudieron cargar los datos de prueba: {Motivo}", ex.GetBaseException().Message);
        }
    }
}
