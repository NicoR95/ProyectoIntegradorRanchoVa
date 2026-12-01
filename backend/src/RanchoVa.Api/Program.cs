using System.Text.Json.Serialization;
using RanchoVa.Api.Autenticacion;
using RanchoVa.Api.Errores;
using RanchoVa.Application;
using RanchoVa.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Capas de la solución (sección 2.8 del documento)
builder.Services.AddAplicacion();
builder.Services.AddInfraestructura(builder.Configuration);

// Presentación
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ManejadorErrores>();

// Seguridad: Amazon Cognito + autorización por rol (CU-01, RNF-01)
builder.Services.AddAutenticacionCognito(builder.Configuration);

// El front-end (React) corre en otro origen durante el desarrollo
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
    app.MapOpenApi(); // documento OpenAPI en /openapi/v1.json
else
    app.UseHttpsRedirection();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
