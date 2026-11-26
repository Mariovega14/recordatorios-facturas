using System.Globalization;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

public class RedactorDeCorreoTests
{
    private static readonly Cliente Cliente = new("c1", "José Peña & Cía", "jose@correo.com");
    private static readonly Factura Factura = new("f1", "c1", "FAC-1001", 1_500_000m, new DateTime(2026, 11, 5), EstadoFactura.PrimerRecordatorio);
    private static readonly TransicionDeEstado Transicion = PoliticaDeTransicion.ObtenerTransicion(EstadoFactura.PrimerRecordatorio)!;

    [Fact]
    public void ArmaDestinatarioAsuntoYMensajeDeLaTransicion()
    {
        var correo = RedactorDeCorreo.Redactar(Cliente, Factura, Transicion);

        Assert.Equal("jose@correo.com", correo.Para);
        Assert.Equal("Recordatorio de la factura FAC-1001", correo.Asunto);
        Assert.Contains("La factura ha pasado a segundo recordatorio", correo.CuerpoTexto);
        Assert.Contains("La factura ha pasado a segundo recordatorio", correo.CuerpoHtml);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("es-ES")]
    [InlineData("")]
    public void ElValorYLaFechaNoDependenDeLaCulturaDelServidor(string culturaDelServidor)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culturaDelServidor);

            var correo = RedactorDeCorreo.Redactar(Cliente, Factura, Transicion);

            Assert.Contains("$ 1.500.000", correo.CuerpoTexto);
            Assert.Contains("5 de noviembre de 2026", correo.CuerpoTexto);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ElHtmlEscapaLosDatosDelCliente()
    {
        var correo = RedactorDeCorreo.Redactar(Cliente, Factura, Transicion);

        Assert.Contains("José Peña &amp; Cía", correo.CuerpoHtml);
        Assert.DoesNotContain("Peña & Cía", correo.CuerpoHtml);
    }
}
