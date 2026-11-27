using Recordatorios.Domain;

namespace Recordatorios.Domain.Tests;

public class PoliticaDeTransicionTests
{
    private static readonly DateTime Vencimiento = new(2026, 12, 10);
    private readonly PoliticaDeTransicion _politica = new();

    private static Factura FacturaEn(string estado, DateTime? ultimoAviso = null) =>
        new("f1", "c1", "FAC-1", 100m, new DateTime(2026, 11, 10), Vencimiento, estado, ultimoAviso);

    [Fact]
    public void PrimerRecordatorio_PasaASegundoRecordatorio_UnDiaAntes()
    {
        var transicion = _politica.ObtenerTransicion(EstadoFactura.PrimerRecordatorio);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.SegundoRecordatorio, transicion.EstadoSiguiente);
        Assert.Equal("La factura ha pasado a segundo recordatorio", transicion.Mensaje);
        Assert.Equal(1, transicion.DiasAntesDelVencimiento);
    }

    [Fact]
    public void SegundoRecordatorio_PasaADesactivado_ElDiaDelVencimiento()
    {
        var transicion = _politica.ObtenerTransicion(EstadoFactura.SegundoRecordatorio);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.Desactivado, transicion.EstadoSiguiente);
        Assert.Equal("La factura va a ser desactivada", transicion.Mensaje);
        Assert.Equal(0, transicion.DiasAntesDelVencimiento);
    }

    [Fact]
    public void SoloSeRevisanLosEstadosDelEnunciado()
    {
        Assert.Equal([EstadoFactura.PrimerRecordatorio, EstadoFactura.SegundoRecordatorio], _politica.EstadosEnRecordatorio);
    }

    [Theory]
    [InlineData(EstadoFactura.Activo)]
    [InlineData(EstadoFactura.Desactivado)]
    [InlineData("estadodesconocido")]
    public void OtrosEstados_NoGeneranAccion(string estado)
    {
        Assert.False(_politica.RequiereRecordatorio(estado));
        Assert.Null(_politica.ObtenerTransicion(estado));
    }

    [Theory]
    [InlineData(EstadoFactura.PrimerRecordatorio, 2, false)]
    [InlineData(EstadoFactura.PrimerRecordatorio, 1, true)]
    [InlineData(EstadoFactura.SegundoRecordatorio, 1, false)]
    [InlineData(EstadoFactura.SegundoRecordatorio, 0, true)]
    [InlineData(EstadoFactura.SegundoRecordatorio, -5, true)]
    [InlineData(EstadoFactura.Activo, -5, false)]
    [InlineData(EstadoFactura.Desactivado, -5, false)]
    public void LaRevisionAutomatica_AvanzaSoloCuandoLlegaSuDia(string estado, int diasParaVencer, bool avanza)
    {
        var hoy = Vencimiento.AddDays(-diasParaVencer);

        var transicion = _politica.TransicionAutomatica(FacturaEn(estado), hoy);

        Assert.Equal(avanza, transicion is not null);
    }

    [Fact]
    public void LaRevisionAutomatica_NoAvanzaSiYaSeAvisoHoy()
    {
        var hoy = Vencimiento.AddDays(-1);

        Assert.Null(_politica.TransicionAutomatica(FacturaEn(EstadoFactura.PrimerRecordatorio, ultimoAviso: hoy), hoy));
        Assert.NotNull(_politica.TransicionAutomatica(FacturaEn(EstadoFactura.PrimerRecordatorio, ultimoAviso: hoy.AddDays(-1)), hoy));
    }

    [Fact]
    public void UnaFilaNueva_AmpliaLaPolitica_SinCambiarSuCodigo()
    {
        var conTercerPaso = new PoliticaDeTransicion(
        [
            .. PoliticaDeTransicion.TablaDelEnunciado,
            new TransicionDeEstado(EstadoFactura.Activo, EstadoFactura.PrimerRecordatorio,
                "Tu factura está próxima a vencer", DiasAntesDelVencimiento: 3, "recibirás el primer recordatorio"),
        ]);

        Assert.True(conTercerPaso.RequiereRecordatorio(EstadoFactura.Activo));
        Assert.Equal(3, conTercerPaso.MaximoDiasDeAnticipacion);
        Assert.False(_politica.RequiereRecordatorio(EstadoFactura.Activo));
    }
}
