using Recordatorios.Application.CasosDeUso;
using Recordatorios.Application.Tests.Fakes;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

/// <summary>
/// Calendario de la política: 2 días antes del vencimiento pasa a primer recordatorio,
/// 1 día antes a segundo recordatorio y el día del vencimiento se desactiva.
/// </summary>
public class RevisarVencimientosTests
{
    private static readonly DateTime Vencimiento = new(2026, 12, 10);

    private readonly FakeClienteRepository _clientes = new();
    private readonly FakeFacturaRepository _facturas = new();
    private readonly FakeEmailSender _email = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 12, 1));
    private readonly RevisarVencimientos _revision;

    public RevisarVencimientosTests()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));
        _clientes.Clientes.Add(new Cliente("c2", "Luis", "luis@correo.com"));
        _revision = new RevisarVencimientos(
            _clientes, _facturas, new EnviadorDeRecordatorio(_facturas, _email, _reloj), _reloj);
    }

    private void AgregarFactura(string id, string estado, DateTime? vencimiento = null, string clienteId = "c1") =>
        _facturas.Facturas.Add(new Factura(
            id, clienteId, $"FAC-{id}", 100m, new DateTime(2026, 11, 10), vencimiento ?? Vencimiento, estado));

    private void HoyEs(DateTime dia) => _reloj.AvanzarDias((dia.Date - _reloj.Hoy).Days);

    [Fact]
    public async Task ConMasDeDosDiasParaVencer_NoHaceNada()
    {
        AgregarFactura("f1", EstadoFactura.Activo);
        HoyEs(Vencimiento.AddDays(-3));

        var resultado = await _revision.EjecutarAsync();

        Assert.Empty(resultado);
        Assert.Empty(_email.Enviados);
        Assert.Equal(EstadoFactura.Activo, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task SigueElCalendarioCompleto_UnPasoPorDia()
    {
        AgregarFactura("f1", EstadoFactura.Activo);

        HoyEs(Vencimiento.AddDays(-2));
        await _revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));
        Assert.Contains("Tu factura está próxima a vencer", _email.Enviados[^1].CuerpoTexto);
        Assert.Contains("vence en 2 días", _email.Enviados[^1].CuerpoTexto);

        HoyEs(Vencimiento.AddDays(-1));
        await _revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
        Assert.Contains("La factura ha pasado a segundo recordatorio", _email.Enviados[^1].CuerpoTexto);

        HoyEs(Vencimiento);
        await _revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.Desactivado, _facturas.EstadoDe("f1"));
        Assert.Contains("La factura va a ser desactivada", _email.Enviados[^1].CuerpoTexto);

        Assert.Equal(3, _email.Enviados.Count);
    }

    [Fact]
    public async Task EjecutarlaDosVecesElMismoDia_NoEnviaUnSegundoAviso()
    {
        AgregarFactura("f1", EstadoFactura.Activo);
        HoyEs(Vencimiento);

        await _revision.EjecutarAsync();
        var segunda = await _revision.EjecutarAsync();

        Assert.Single(_email.Enviados);
        Assert.Empty(segunda);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task UnaFacturaAtrasada_NoSeSaltaAvisos_AvanzaUnPasoCadaDia()
    {
        AgregarFactura("f1", EstadoFactura.Activo, vencimiento: Vencimiento);
        HoyEs(Vencimiento.AddDays(5));

        await _revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));

        _reloj.AvanzarDias(1);
        await _revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));

        _reloj.AvanzarDias(1);
        await _revision.EjecutarAsync();
        Assert.Equal(EstadoFactura.Desactivado, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task SiElCorreoFalla_NoAvanza_YSeReintentaEnLaSiguienteRevision()
    {
        AgregarFactura("f1", EstadoFactura.Activo);
        HoyEs(Vencimiento.AddDays(-2));
        _email.Fallar = true;

        var resultado = await _revision.EjecutarAsync();

        Assert.False(Assert.Single(Assert.Single(resultado).Facturas).CorreoEnviado);
        Assert.Equal(EstadoFactura.Activo, _facturas.EstadoDe("f1"));
        Assert.Null(_facturas.Obtener("f1").FechaUltimoAviso);

        _email.Fallar = false;
        await _revision.EjecutarAsync();

        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task UnAvisoManualHoy_EvitaQueLaRevisionEnvieOtroElMismoDia()
    {
        AgregarFactura("f1", EstadoFactura.Activo);
        HoyEs(Vencimiento.AddDays(-1));
        var manual = new ProcesarRecordatorios(_clientes, _facturas, new EnviadorDeRecordatorio(_facturas, _email, _reloj));

        await manual.EjecutarParaFacturaAsync("f1");
        await _revision.EjecutarAsync();

        Assert.Single(_email.Enviados);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task LasDesactivadas_NoSeTocan()
    {
        AgregarFactura("f1", EstadoFactura.Desactivado, vencimiento: Vencimiento.AddDays(-30));
        HoyEs(Vencimiento);

        await _revision.EjecutarAsync();

        Assert.Empty(_email.Enviados);
    }

    [Fact]
    public async Task AgrupaLosResultadosPorCliente()
    {
        AgregarFactura("f1", EstadoFactura.Activo, clienteId: "c1");
        AgregarFactura("f2", EstadoFactura.PrimerRecordatorio, clienteId: "c2");
        AgregarFactura("f3", EstadoFactura.Activo, vencimiento: Vencimiento.AddDays(20), clienteId: "c2");
        HoyEs(Vencimiento.AddDays(-1));

        var resultado = await _revision.EjecutarAsync();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(["f1"], resultado.Single(r => r.ClienteId == "c1").Facturas.Select(f => f.FacturaId));
        Assert.Equal(["f2"], resultado.Single(r => r.ClienteId == "c2").Facturas.Select(f => f.FacturaId));
        Assert.Equal(EstadoFactura.Activo, _facturas.EstadoDe("f3"));
    }
}
