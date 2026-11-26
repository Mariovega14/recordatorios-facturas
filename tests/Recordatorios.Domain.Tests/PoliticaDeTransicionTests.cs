using Recordatorios.Domain;

namespace Recordatorios.Domain.Tests;

public class PoliticaDeTransicionTests
{
    [Fact]
    public void PrimerRecordatorio_PasaASegundoRecordatorio()
    {
        var transicion = PoliticaDeTransicion.ObtenerTransicion(EstadoFactura.PrimerRecordatorio);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.SegundoRecordatorio, transicion.EstadoSiguiente);
        Assert.Equal("La factura ha pasado a segundo recordatorio", transicion.Mensaje);
    }

    [Fact]
    public void SegundoRecordatorio_PasaADesactivado()
    {
        var transicion = PoliticaDeTransicion.ObtenerTransicion(EstadoFactura.SegundoRecordatorio);

        Assert.NotNull(transicion);
        Assert.Equal(EstadoFactura.Desactivado, transicion.EstadoSiguiente);
        Assert.Equal("La factura va a ser desactivada", transicion.Mensaje);
    }

    [Theory]
    [InlineData(EstadoFactura.PrimerRecordatorio)]
    [InlineData(EstadoFactura.SegundoRecordatorio)]
    public void EstadosDeRecordatorio_RequierenRecordatorio(string estado)
    {
        Assert.True(PoliticaDeTransicion.RequiereRecordatorio(estado));
    }

    [Theory]
    [InlineData(EstadoFactura.Activo)]
    [InlineData(EstadoFactura.Desactivado)]
    [InlineData("estadodesconocido")]
    public void OtrosEstados_NoGeneranAccion(string estado)
    {
        Assert.False(PoliticaDeTransicion.RequiereRecordatorio(estado));
        Assert.Null(PoliticaDeTransicion.ObtenerTransicion(estado));
    }
}
