using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RanchoVa.Application.Comun;
using RanchoVa.Domain.Comun;

namespace RanchoVa.Api.Errores;

/// <summary>
/// Traduce las excepciones a respuestas HTTP con formato ProblemDetails,
/// para que el front-end muestre el mensaje de la regla de negocio.
/// </summary>
public sealed class ManejadorErrores(IProblemDetailsService problemDetails, ILogger<ManejadorErrores> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (estado, titulo) = exception switch
        {
            ReglaNegocioException => (StatusCodes.Status400BadRequest, "Regla de negocio"),
            NoEncontradoException => (StatusCodes.Status404NotFound, "No encontrado"),
            ConflictoException => (StatusCodes.Status409Conflict, "Conflicto"),
            CredencialesInvalidasException => (StatusCodes.Status401Unauthorized, "No autorizado"),
            AccesoDenegadoException => (StatusCodes.Status403Forbidden, "Acceso denegado"),
            _ => (StatusCodes.Status500InternalServerError, "Error inesperado")
        };

        if (estado == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Error no controlado");

        httpContext.Response.StatusCode = estado;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = estado,
                Title = titulo,
                Detail = estado == StatusCodes.Status500InternalServerError
                    ? "Ocurrió un error inesperado. Intentá de nuevo."
                    : exception.Message
            }
        });
    }
}
