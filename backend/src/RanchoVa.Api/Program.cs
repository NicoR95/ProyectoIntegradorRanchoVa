using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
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

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi(); // documento OpenAPI en /openapi/v1.json
else
    app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Primer arranque con la base vacía: crea el Administrador inicial (ver appsettings, sección AdminInicial)
await app.CrearAdministradorInicialAsync();

// Solo en desarrollo: catálogo de ejemplo y usuario «cajero» (ver appsettings.Development.json)
await app.CargarDatosDePruebaAsync();

app.Run();
