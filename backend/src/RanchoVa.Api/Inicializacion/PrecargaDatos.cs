using RanchoVa.Application.DatosDePrueba;

namespace RanchoVa.Api.Inicializacion;

public static class PrecargaDatos
{
    /// <summary>
    /// Con «DatosDePrueba:Cargar» en true carga el catálogo de ejemplo y el usuario «cajero».
    /// En desarrollo lo activa appsettings.Development.json; en el servidor académico se activa con la
    /// variable DatosDePrueba__Cargar=true para que los correctores tengan datos. No duplica: solo agrega lo que falta.
    /// </summary>
    public static async Task CargarDatosDePruebaAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("DatosDePrueba:Cargar"))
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
