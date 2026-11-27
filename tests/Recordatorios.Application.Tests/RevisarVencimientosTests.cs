using Recordatorios.Application.CasosDeUso;
using Recordatorios.Application.Tests.Fakes;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

/// <summary>
/// Calendario de la política: 1 día antes del vencimiento, primer recordatorio pasa a segundo;
/// el día del vencimiento, segundo recordatorio pasa a desactivado. Las demás facturas no se tocan.
/// </summary>
public class RevisarVencimientosTests
{
    private static readonly DateTime Vencimiento = new(2026, 12, 10);

    private readonly FakeClienteRepository _clientes = new();
    private readonly FakeFacturaRepository _facturas = new();
    private readonly FakeEmailSender _email = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 12, 1));

    public RevisarVencimientosTests()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));
        _clientes.Clientes.Add(new Cliente("c2", "Luis", "luis@correo.com"));
    }

    private RevisarVencimientos Revision(IPoliticaDeTransicion? politica = null)
    {
        politica ??= new PoliticaDeTransicion();
        return new RevisarVencimientos(_clientes, _facturas, Componer.Enviador(_facturas, _email, _reloj, politica), politica, _reloj);
    }

    private void AgregarFactura(string id, string estado, DateTime? vencimiento = null, string clienteId = "c1") =>
        _facturas.Agregar(new Factura(
            id, clienteId, $"FAC-{id}", 100m, new DateTime(2026, 11, 10), vencimiento ?? Vencimiento, estado));

    [Fact]
    public async Task ConMasDeUnDiaParaVencer_NoHaceNada()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _reloj.IrA(Vencimiento.AddDays(-2));

        var resultado = await Revision().EjecutarAsync();

        Assert.Empty(resultado);
        Assert.Empty(_email.Enviados);
    }

    [Fact]
    public async Task SigueElCalendarioCompleto_UnPasoPorDia()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        var revision = Revision();

        _reloj.IrA(Vencimiento.AddDays(-1));
        await revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
        Assert.Contains("La factura ha pasado a segundo recordatorio", _email.Enviados[^1].CuerpoTexto);
        Assert.Contains("vence mañana", _email.Enviados[^1].CuerpoTexto);

        _reloj.IrA(Vencimiento);
        await revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.Desactivado, _facturas.EstadoDe("f1"));
        Assert.Contains("La factura va a ser desactivada", _email.Enviados[^1].CuerpoTexto);

        Assert.Equal(2, _email.Enviados.Count);
    }

    [Theory]
    [InlineData(EstadoFactura.Activo)]
    [InlineData(EstadoFactura.Desactivado)]
    public async Task LasFacturasFueraDeRecordatorio_NoSeTocanNuncaAunqueVenzan(string estado)
    {
        AgregarFactura("f1", estado, vencimiento: Vencimiento.AddDays(-5));
        _reloj.IrA(Vencimiento);

        await Revision().EjecutarAsync();

        Assert.Empty(_email.Enviados);
        Assert.Equal(estado, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task EjecutarlaDosVecesElMismoDia_NoEnviaUnSegundoAviso()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _reloj.IrA(Vencimiento);
        var revision = Revision();

        await revision.EjecutarAsync();
        var segunda = await revision.EjecutarAsync();

        Assert.Single(_email.Enviados);
        Assert.Empty(segunda);
        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task UnaFacturaAtrasada_NoSeSaltaAvisos_AvanzaUnPasoCadaDia()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _reloj.IrA(Vencimiento.AddDays(5));
        var revision = Revision();

        await revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));

        _reloj.AvanzarDias(1);
        await revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.Desactivado, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task SiElCorreoFalla_NoAvanza_YSeReintentaEnLaSiguienteRevision()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _reloj.IrA(Vencimiento.AddDays(-1));
        var revision = Revision();
        _email.Fallar = true;

        var resultado = await revision.EjecutarAsync();

        Assert.False(Assert.Single(Assert.Single(resultado).Facturas).CorreoEnviado);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));
        Assert.Null(_facturas.Obtener("f1").FechaUltimoAviso);

        _email.Fallar = false;
        await revision.EjecutarAsync();

        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task UnAvisoManualHoy_EvitaQueLaRevisionEnvieOtroElMismoDia()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _reloj.IrA(Vencimiento);
        var politica = new PoliticaDeTransicion();
        var manual = new ProcesarRecordatorios(_clientes, _facturas, Componer.Enviador(_facturas, _email, _reloj, politica), politica);

        await manual.EjecutarParaFacturaAsync("f1");
        await Revision(politica).EjecutarAsync();

        Assert.Single(_email.Enviados);
        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task AgrupaLosResultadosPorCliente()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio, clienteId: "c1");
        AgregarFactura("f2", EstadoFactura.SegundoRecordatorio, vencimiento: Vencimiento.AddDays(-1), clienteId: "c2");
        AgregarFactura("f3", EstadoFactura.PrimerRecordatorio, vencimiento: Vencimiento.AddDays(20), clienteId: "c2");
        _reloj.IrA(Vencimiento.AddDays(-1));

        var resultado = await Revision().EjecutarAsync();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(["f1"], resultado.Single(r => r.ClienteId == "c1").Facturas.Select(f => f.FacturaId));
        Assert.Equal(["f2"], resultado.Single(r => r.ClienteId == "c2").Facturas.Select(f => f.FacturaId));
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f3"));
    }

    [Fact]
    public async Task UnaPoliticaDistinta_SeAplicaSinModificarElCasoDeUso()
    {
        // Abierto/cerrado: otra tabla (aquí, avisar 5 días antes) cambia el comportamiento sin tocar RevisarVencimientos.
        var avisoAnticipado = new PoliticaDeTransicion(
        [
            new TransicionDeEstado(EstadoFactura.PrimerRecordatorio, EstadoFactura.SegundoRecordatorio,
                "La factura ha pasado a segundo recordatorio", DiasAntesDelVencimiento: 5, "la factura pasará a segundo recordatorio"),
        ]);
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _reloj.IrA(Vencimiento.AddDays(-5));

        await Revision(avisoAnticipado).EjecutarAsync();

        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
    }
}
