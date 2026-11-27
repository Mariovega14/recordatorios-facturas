using Recordatorios.Api.Contratos;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Api.Middleware;

/// <summary>Traduce las excepciones a respuestas HTTP con la forma uniforme de la API.</summary>
public sealed class ManejoDeErroresMiddleware(RequestDelegate next, ILogger<ManejoDeErroresMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (RecursoNoEncontradoException ex)
        {
            await EscribirErrorAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (ValidacionException ex)
        {
            await EscribirErrorAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (ReglaDeNegocioException ex)
        {
            await EscribirErrorAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (Exception ex) when (!context.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Error no controlado en {Ruta}", context.Request.Path);
            await EscribirErrorAsync(context, StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado.");
        }
    }

    private static Task EscribirErrorAsync(HttpContext context, int statusCode, string mensaje)
    {
        // Si ya se empezó a enviar la respuesta, no se puede reemplazar por el error.
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }

        context.Response.StatusCode = statusCode;
        return context.Response.WriteAsJsonAsync(RespuestaApi.Fallo(mensaje));
    }
}
