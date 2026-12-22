using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Api.Controllers;
using RanchoVa.Api.Errores;
using RanchoVa.Api.Inicializacion;
using RanchoVa.Application;
using RanchoVa.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Capas de la solución (sección 2.8 del documento)
builder.Services.AddAplicacion();
builder.Services.AddInfraestructura(builder.Configuration, builder.Environment.ContentRootPath);

// Presentación
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();

// Seguridad: inicio de sesión propio con JWT + autorización por rol (CU-01, RNF-01)
builder.Services.AddAutenticacionJwt(builder.Configuration);

// Límite de intentos de inicio de sesión por dirección IP (fuerza bruta)
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy(LimiteIntentos.Politica, contexto =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = LimiteIntentos.IntentosPorMinuto,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    o.OnRejected = async (contexto, ct) =>
    {
        contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await contexto.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Demasiados intentos",
            Detail = "Demasiados intentos de inicio de sesión. Esperá un minuto y volvé a probar."
        }, ct);
    };
});

// El front-end (React) corre en otro origen durante el desarrollo
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod()));

// En el servidor, Nginx recibe el HTTPS y le pasa la llamada a la API por la red interna de Docker.
// Estos encabezados le dicen a la API la IP real del cliente (límite de intentos) y que el pedido vino por HTTPS.
var detrasDeProxy = builder.Configuration.GetValue<bool>("Proxy:Habilitado");
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear(); // solo Nginx llega a la API: el puerto no se publica fuera del servidor
    o.KnownProxies.Clear();
});

var app = builder.Build();

if (detrasDeProxy)
    app.UseForwardedHeaders();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi(); // documento OpenAPI en /openapi/v1.json
else if (!detrasDeProxy)
    app.UseHttpsRedirection(); // detrás de Nginx la redirección a HTTPS la hace Nginx

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Verificación de salud para el despliegue (Anexo de despliegue, verificación posterior)
app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok", hora = DateTime.Now })).AllowAnonymous();

// En el servidor: aplica las migraciones pendientes antes de crear el Administrador inicial
await app.AplicarMigracionesAsync();

// Primer arranque con la base vacía: crea el Administrador inicial (ver appsettings, sección AdminInicial)
await app.CrearAdministradorInicialAsync();

// Solo en desarrollo: catálogo de ejemplo y usuario «cajero» (ver appsettings.Development.json)
await app.CargarDatosDePruebaAsync();

app.Run();
