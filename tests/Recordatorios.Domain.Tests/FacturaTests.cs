using Recordatorios.Domain;

namespace Recordatorios.Domain.Tests;

public class FacturaTests
{
    private static readonly DateTime Vencimiento = new(2026, 12, 10);
    private readonly PoliticaDeTransicion _politica = new();

    private static Factura FacturaEn(string estado) =>
        new("f1", "c1", "FAC-1", 100m, new DateTime(2026, 11, 10), Vencimiento, estado);

    [Fact]
    public void RegistrarAviso_AvanzaAlEstadoSiguiente_YGuardaElDia()
    {
        var factura = FacturaEn(EstadoFactura.PrimerRecordatorio);
        var dia = new DateTime(2026, 12, 9, 15, 30, 0);

        factura.RegistrarAviso(_politica.ObtenerTransicion(EstadoFactura.PrimerRecordatorio)!, dia);

        Assert.Equal(EstadoFactura.SegundoRecordatorio, factura.Estado);
        Assert.Equal(dia.Date, factura.FechaUltimoAviso);
        Assert.True(factura.FueAvisadaEl(dia));
    }

    [Fact]
    public void RegistrarAviso_ConUnPasoQueNoParteDeSuEstado_RompeLaRegla()
    {
        var factura = FacturaEn(EstadoFactura.SegundoRecordatorio);
        var pasoDeOtroEstado = _politica.ObtenerTransicion(EstadoFactura.PrimerRecordatorio)!;

        Assert.Throws<ReglaDeNegocioException>(() => factura.RegistrarAviso(pasoDeOtroEstado, Vencimiento));
        Assert.Equal(EstadoFactura.SegundoRecordatorio, factura.Estado);
        Assert.Null(factura.FechaUltimoAviso);
    }

    [Fact]
    public void NoSePuedeCrearConUnEstadoDesconocido()
    {
        Assert.Throws<ReglaDeNegocioException>(() => FacturaEn("pagada"));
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
