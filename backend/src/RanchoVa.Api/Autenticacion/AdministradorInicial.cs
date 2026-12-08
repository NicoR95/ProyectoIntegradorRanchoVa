using RanchoVa.Application.Servicios;

namespace RanchoVa.Api.Autenticacion;

public static class AdministradorInicial
{
    /// <summary>
    /// Al arrancar la API, si la base no tiene usuarios, crea el Administrador de la sección
    /// «AdminInicial» de appsettings y muestra su contraseña temporal en la consola, una sola vez.
    /// En el primer ingreso el sistema obliga a reemplazarla (CU-01, flujo 2b).
    /// </summary>
    public static async Task CrearAdministradorInicialAsync(this WebApplication app)
    {
        var nombreUsuario = app.Configuration["AdminInicial:NombreUsuario"];
        var nombreCompleto = app.Configuration["AdminInicial:NombreCompleto"];
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(nombreCompleto))
            return;

        try
        {
            await using var alcance = app.Services.CreateAsyncScope();
            var servicio = alcance.ServiceProvider.GetRequiredService<AdministradorInicialServicio>();
            var temporal = await servicio.CrearSiNoHayUsuariosAsync(nombreUsuario, nombreCompleto, CancellationToken.None);

            if (temporal is not null)
            {
                app.Logger.LogWarning(
                    "Se creó el Administrador inicial «{Usuario}». Contraseña temporal: {Temporal} — " +
                    "Ingresá con ella en la aplicación; te va a pedir que elijas tu contraseña definitiva.",
                    nombreUsuario, temporal);
            }
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(
                "No se pudo revisar el Administrador inicial: {Motivo} ¿Ya creaste la base con «dotnet ef database update»? (README, paso 2)",
                ex.GetBaseException().Message);
        }
    }
}
