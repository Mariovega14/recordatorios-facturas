using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Recordatorios.Api.Contratos;

namespace Recordatorios.Api.Tests;

public class RespuestaDeSolicitudInvalidaTests
{
    private static ModelStateDictionary ConErrores(params string[] claves)
    {
        var estado = new ModelStateDictionary();
        foreach (var clave in claves)
        {
            estado.AddModelError(clave, "error de ASP.NET en inglés");
        }
        return estado;
    }

    [Fact]
    public void CuerpoVacioOJsonInvalido_PideUnCuerpoJsonValido()
    {
        var mensaje = RespuestaDeSolicitudInvalida.Mensaje(ConErrores(string.Empty, "solicitud"));

        Assert.Equal("La solicitud debe incluir un cuerpo en formato JSON válido.", mensaje);
    }

    [Fact]
    public void UnCampoConFormatoIncorrecto_LoNombra()
    {
        var mensaje = RespuestaDeSolicitudInvalida.Mensaje(ConErrores("$.valor", "solicitud"));

        Assert.Equal("El campo \"valor\" tiene un formato inválido.", mensaje);
    }

    [Fact]
    public void VariosCamposConFormatoIncorrecto_LosNombraATodos()
    {
        var mensaje = RespuestaDeSolicitudInvalida.Mensaje(ConErrores("$.valor", "$.fechaVencimiento"));

        Assert.Equal("Los campos \"valor\", \"fechaVencimiento\" tienen un formato inválido.", mensaje);
    }

    [Fact]
    public void OtroError_DevuelveUnMensajeGenerico()
    {
        Assert.Equal("La solicitud no es válida.", RespuestaDeSolicitudInvalida.Mensaje(ConErrores("id")));
    }

    [Fact]
    public void LaRespuesta_EsUn400ConLaFormaUniforme()
    {
        var contexto = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor(), ConErrores("$.valor"));

        var resultado = Assert.IsType<BadRequestObjectResult>(RespuestaDeSolicitudInvalida.Crear(contexto));

        var cuerpo = Assert.IsType<RespuestaApi<object>>(resultado.Value);
        Assert.False(cuerpo.Exito);
        Assert.Null(cuerpo.Datos);
        Assert.Equal("El campo \"valor\" tiene un formato inválido.", cuerpo.Error);
    }
}
