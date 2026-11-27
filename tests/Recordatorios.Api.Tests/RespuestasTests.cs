using Recordatorios.Api.Contratos;
using Recordatorios.Domain;

namespace Recordatorios.Api.Tests;

public class RespuestasTests
{
    [Fact]
    public void ClienteRespuesta_CopiaLosDatosPublicosDelCliente()
    {
        var respuesta = ClienteRespuesta.Desde(new Cliente("c1", "Ana", "ana@correo.com"));

        Assert.Equal(new ClienteRespuesta("c1", "Ana", "ana@correo.com"), respuesta);
    }

    [Fact]
    public void FacturaCreadaRespuesta_NoExponeDatosInternosComoElUltimoAviso()
    {
        var factura = new Factura("f1", "c1", "FAC-1", 100m, new DateTime(2026, 11, 1), new DateTime(2026, 12, 1),
            EstadoFactura.PrimerRecordatorio, fechaUltimoAviso: new DateTime(2026, 11, 30));

        var respuesta = FacturaCreadaRespuesta.Desde(factura);

        Assert.Equal("FAC-1", respuesta.Numero);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, respuesta.Estado);
        Assert.DoesNotContain(typeof(FacturaCreadaRespuesta).GetProperties(), p => p.Name == nameof(Factura.FechaUltimoAviso));
    }
}
