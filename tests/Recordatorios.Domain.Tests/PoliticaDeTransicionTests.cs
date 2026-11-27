using Recordatorios.Domain;

namespace Recordatorios.Domain.Tests;

public class PoliticaDeTransicionTests
{
    private static readonly DateTime Vencimiento = new(2026, 12, 10);

    private static Factura FacturaEn(string estado, DateTime? ultimoAviso = null) =>
        new("f1", "c1", "FAC-1", 100m, new DateTime(2026, 11, 10), Vencimiento, estado, ultimoAviso);

    [Fact]
    public void Activo_PasaAPrimerRecordatorio_DosDiasAntesDelVencimiento()
    {
        var transicion = PoliticaDeTransicion.ObtenerTransicion(EstadoFactura.Activo);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, transicion.EstadoSiguiente);
        Assert.Equal(2, transicion.DiasAntesDelVencimiento);
    }

    [Fact]
    public void PrimerRecordatorio_PasaASegundoRecordatorio_UnDiaAntes()
    {
        var transicion = PoliticaDeTransicion.ObtenerTransicion(EstadoFactura.PrimerRecordatorio);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.SegundoRecordatorio, transicion.EstadoSiguiente);
        Assert.Equal("La factura ha pasado a segundo recordatorio", transicion.Mensaje);
        Assert.Equal(1, transicion.DiasAntesDelVencimiento);
    }

    [Fact]
    public void SegundoRecordatorio_PasaADesactivado_ElDiaDelVencimiento()
    {
        var transicion = PoliticaDeTransicion.ObtenerTransicion(EstadoFactura.SegundoRecordatorio);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.Desactivado, transicion.EstadoSiguiente);
        Assert.Equal("La factura va a ser desactivada", transicion.Mensaje);
        Assert.Equal(0, transicion.DiasAntesDelVencimiento);
    }

    [Theory]
    [InlineData(EstadoFactura.Desactivado)]
    [InlineData("estadodesconocido")]
    public void SinSiguientePaso_NoHayTransicion(string estado)
    {
        Assert.Null(PoliticaDeTransicion.ObtenerTransicion(estado));
    }

    [Theory]
    [InlineData(EstadoFactura.PrimerRecordatorio, true)]
    [InlineData(EstadoFactura.SegundoRecordatorio, true)]
    [InlineData(EstadoFactura.Activo, false)]
    [InlineData(EstadoFactura.Desactivado, false)]
    public void ElEnvioDelEnunciado_SoloRevisaLosEstadosDeRecordatorio(string estado, bool requiere)
    {
        Assert.Equal(requiere, PoliticaDeTransicion.RequiereRecordatorio(estado));
    }

    [Theory]
    [InlineData(EstadoFactura.Activo, 3, false)]
    [InlineData(EstadoFactura.Activo, 2, true)]
    [InlineData(EstadoFactura.PrimerRecordatorio, 2, false)]
    [InlineData(EstadoFactura.PrimerRecordatorio, 1, true)]
    [InlineData(EstadoFactura.SegundoRecordatorio, 1, false)]
    [InlineData(EstadoFactura.SegundoRecordatorio, 0, true)]
    [InlineData(EstadoFactura.SegundoRecordatorio, -5, true)]
    [InlineData(EstadoFactura.Desactivado, -5, false)]
    public void LaRevisionAutomatica_AvanzaSoloCuandoLlegaSuDia(string estado, int diasParaVencer, bool avanza)
    {
        var hoy = Vencimiento.AddDays(-diasParaVencer);

        var transicion = PoliticaDeTransicion.TransicionAutomatica(FacturaEn(estado), hoy);

        Assert.Equal(avanza, transicion is not null);
    }

    [Fact]
    public void LaRevisionAutomatica_NoAvanzaSiYaSeAvisoHoy()
    {
        var hoy = Vencimiento.AddDays(-1);

        Assert.Null(PoliticaDeTransicion.TransicionAutomatica(FacturaEn(EstadoFactura.PrimerRecordatorio, ultimoAviso: hoy), hoy));
        Assert.NotNull(PoliticaDeTransicion.TransicionAutomatica(FacturaEn(EstadoFactura.PrimerRecordatorio, ultimoAviso: hoy.AddDays(-1)), hoy));
    }

    [Theory]
    [InlineData(-2, 2)]
    [InlineData(0, 0)]
    [InlineData(3, -3)]
    public void DiasParaVencer_SeCuentanEnDiasCalendario(int desplazamiento, int esperado)
    {
        var hoy = Vencimiento.AddDays(desplazamiento).AddHours(23);

        Assert.Equal(esperado, FacturaEn(EstadoFactura.Activo).DiasParaVencer(hoy));
    }
}
