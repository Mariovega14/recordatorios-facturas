using System.Globalization;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

public class RedactorDeCorreoTests
{
    private static readonly DateTime Vencimiento = new(2026, 12, 10);
    private static readonly Cliente Cliente = new("c1", "José Peña & Cía", "jose@correo.com");

    private static Factura FacturaEn(string estado) =>
        new("f1", "c1", "FAC-1001", 1_500_000m, new DateTime(2026, 11, 10), Vencimiento, estado);

    private static TransicionDeEstado TransicionDesde(string estado) => PoliticaDeTransicion.ObtenerTransicion(estado)!;

    private static Abstracciones.Correo Redactar(string estado, DateTime hoy) =>
        RedactorDeCorreo.Redactar(Cliente, FacturaEn(estado), TransicionDesde(estado), hoy);

    [Fact]
    public void ArmaDestinatarioAsuntoYMensajeDeLaTransicion()
    {
        var correo = Redactar(EstadoFactura.PrimerRecordatorio, Vencimiento.AddDays(-1));

        Assert.Equal("jose@correo.com", correo.Para);
        Assert.Equal("Recordatorio de la factura FAC-1001", correo.Asunto);
        Assert.Contains("La factura ha pasado a segundo recordatorio", correo.CuerpoTexto);
        Assert.Contains("La factura ha pasado a segundo recordatorio", correo.CuerpoHtml);
    }

    [Fact]
    public void ElPrimerAviso_DiceCuantoFalta_YCuandoLlegaElSegundoRecordatorio()
    {
        var correo = Redactar(EstadoFactura.Activo, Vencimiento.AddDays(-2));

        Assert.Contains("Tu factura está próxima a vencer", correo.CuerpoTexto);
        Assert.Contains("10 de diciembre de 2026 (vence en 2 días)", correo.CuerpoTexto);
        Assert.Contains("Si no se registra el pago, el 9 de diciembre de 2026 la factura pasará a segundo recordatorio.", correo.CuerpoTexto);
    }

    [Fact]
    public void ElSegundoRecordatorio_AvisaQueElDiaDelVencimientoSeraDesactivada()
    {
        var correo = Redactar(EstadoFactura.PrimerRecordatorio, Vencimiento.AddDays(-1));

        Assert.Contains("vence mañana", correo.CuerpoTexto);
        Assert.Contains("Si no se registra el pago, el 10 de diciembre de 2026 la factura será desactivada.", correo.CuerpoTexto);
        Assert.Contains("la factura será desactivada", correo.CuerpoHtml);
    }

    [Fact]
    public void LaDesactivacion_EsElUltimoAviso()
    {
        var correo = Redactar(EstadoFactura.SegundoRecordatorio, Vencimiento);

        Assert.Contains("La factura va a ser desactivada", correo.CuerpoTexto);
        Assert.Contains("vence hoy", correo.CuerpoTexto);
        Assert.Contains("Este es el último aviso para esta factura.", correo.CuerpoTexto);
    }

    [Fact]
    public void SiElProximoPasoYaDeberiaHaberOcurrido_DiceEnLaProximaRevision()
    {
        // Envío manual de una factura activa que ya venció: el segundo recordatorio "tocaba" en el pasado.
        var correo = Redactar(EstadoFactura.Activo, Vencimiento.AddDays(3));

        Assert.Contains("venció hace 3 días", correo.CuerpoTexto);
        Assert.Contains("Si no se registra el pago, en la próxima revisión la factura pasará a segundo recordatorio.", correo.CuerpoTexto);
    }

    [Theory]
    [InlineData(5, "vence en 5 días")]
    [InlineData(1, "vence mañana")]
    [InlineData(0, "vence hoy")]
    [InlineData(-1, "venció ayer")]
    [InlineData(-4, "venció hace 4 días")]
    public void DescribeElPlazo(int dias, string esperado)
    {
        Assert.Equal(esperado, RedactorDeCorreo.DescribirPlazo(dias));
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

            var correo = Redactar(EstadoFactura.PrimerRecordatorio, Vencimiento.AddDays(-1));

            Assert.Contains("$ 1.500.000", correo.CuerpoTexto);
            Assert.Contains("10 de diciembre de 2026", correo.CuerpoTexto);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ElHtmlEscapaLosDatosDelCliente()
    {
        var correo = Redactar(EstadoFactura.PrimerRecordatorio, Vencimiento.AddDays(-1));

        Assert.Contains("José Peña &amp; Cía", correo.CuerpoHtml);
        Assert.DoesNotContain("Peña & Cía", correo.CuerpoHtml);
    }
}
