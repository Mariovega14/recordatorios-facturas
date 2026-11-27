using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Recordatorios.Api.Middleware;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Api.Tests;

public class ManejoDeErroresMiddlewareTests
{
    private static async Task<(int Estado, JsonElement Cuerpo)> EjecutarAsync(RequestDelegate siguiente)
    {
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();
        var middleware = new ManejoDeErroresMiddleware(siguiente, NullLogger<ManejoDeErroresMiddleware>.Instance);

        await middleware.InvokeAsync(contexto);

        contexto.Response.Body.Position = 0;
        using var documento = await JsonDocument.ParseAsync(contexto.Response.Body);
        return (contexto.Response.StatusCode, documento.RootElement.Clone());
    }

    public static TheoryData<Exception, int, string> Errores => new()
    {
        { new RecursoNoEncontradoException("No existe la factura f9."), StatusCodes.Status404NotFound, "No existe la factura f9." },
        { new ValidacionException("El valor debe ser mayor que cero."), StatusCodes.Status400BadRequest, "El valor debe ser mayor que cero." },
        { new ReglaDeNegocioException("La factura no puede aplicar ese paso."), StatusCodes.Status409Conflict, "La factura no puede aplicar ese paso." },
    };

    [Theory]
    [MemberData(nameof(Errores))]
    public async Task CadaErrorControlado_TieneSuCodigoYLaRespuestaUniforme(Exception error, int estadoEsperado, string mensaje)
    {
        var (estado, cuerpo) = await EjecutarAsync(_ => throw error);

        Assert.Equal(estadoEsperado, estado);
        Assert.False(cuerpo.GetProperty("exito").GetBoolean());
        Assert.Equal(JsonValueKind.Null, cuerpo.GetProperty("datos").ValueKind);
        Assert.Equal(mensaje, cuerpo.GetProperty("error").GetString());
    }

    [Fact]
    public async Task UnErrorInesperado_Responde500_SinExponerDetallesInternos()
    {
        var (estado, cuerpo) = await EjecutarAsync(_ => throw new InvalidOperationException("cadena de conexión secreta"));

        Assert.Equal(StatusCodes.Status500InternalServerError, estado);
        Assert.Equal("Ocurrió un error inesperado.", cuerpo.GetProperty("error").GetString());
    }

    [Fact]
    public async Task SinErrores_NoModificaLaRespuesta()
    {
        var contexto = new DefaultHttpContext();
        var middleware = new ManejoDeErroresMiddleware(
            ctx => { ctx.Response.StatusCode = StatusCodes.Status201Created; return Task.CompletedTask; },
            NullLogger<ManejoDeErroresMiddleware>.Instance);

        await middleware.InvokeAsync(contexto);

        Assert.Equal(StatusCodes.Status201Created, contexto.Response.StatusCode);
    }
}
