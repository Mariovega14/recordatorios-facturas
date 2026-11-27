using Recordatorios.Application.CasosDeUso;
using Recordatorios.Application.Errores;
using Recordatorios.Application.Tests.Fakes;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

public class ProcesarRecordatoriosTests
{
    private readonly FakeClienteRepository _clientes = new();
    private readonly FakeFacturaRepository _facturas = new();
    private readonly FakeEmailSender _email = new();
    private readonly FakeReloj _reloj = new(new DateTime(2026, 12, 1));
    private readonly ProcesarRecordatorios _casoDeUso;

    public ProcesarRecordatoriosTests()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));
        _casoDeUso = new ProcesarRecordatorios(
            _clientes, _facturas, Componer.Enviador(_facturas, _email, _reloj), new PoliticaDeTransicion());
    }

    // El envío manual no depende de la fecha: la factura vence lejos y aun así se procesa.
    private void AgregarFactura(string id, string estado, string clienteId = "c1") =>
        _facturas.Agregar(new Factura(
            id, clienteId, $"FAC-{id}", 100m, new DateTime(2026, 11, 1), new DateTime(2027, 1, 31), estado));

    [Fact]
    public async Task FacturaEnPrimerRecordatorio_TerminaEnSegundo_YSeEnviaUnCorreo()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);

        var resultado = await _casoDeUso.EjecutarAsync("c1");

        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
        var correo = Assert.Single(_email.Enviados);
        Assert.Equal("ana@correo.com", correo.Para);
        Assert.Contains("La factura ha pasado a segundo recordatorio", correo.CuerpoTexto);
        var item = Assert.Single(resultado.Facturas);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, item.EstadoAnterior);
        Assert.Equal(EstadoFactura.SegundoRecordatorio, item.EstadoNuevo);
        Assert.True(item.CorreoEnviado);
        Assert.Null(item.Error);
    }

    [Fact]
    public async Task FacturaEnSegundoRecordatorio_TerminaDesactivada_YSeEnviaUnCorreo()
    {
        AgregarFactura("f1", EstadoFactura.SegundoRecordatorio);

        await _casoDeUso.EjecutarAsync("c1");

        Assert.Equal(EstadoFactura.Desactivado, _facturas.EstadoDe("f1"));
        var correo = Assert.Single(_email.Enviados);
        Assert.Contains("La factura va a ser desactivada", correo.CuerpoTexto);
    }

    [Theory]
    [InlineData(EstadoFactura.Activo)]
    [InlineData(EstadoFactura.Desactivado)]
    public async Task FacturaEnOtroEstado_NoSeToca_YNoSeEnviaCorreo(string estado)
    {
        AgregarFactura("f1", estado);

        var resultado = await _casoDeUso.EjecutarAsync("c1");

        Assert.Equal(estado, _facturas.EstadoDe("f1"));
        Assert.Empty(_email.Enviados);
        Assert.Empty(resultado.Facturas);
    }

    [Fact]
    public async Task SiElCorreoFalla_ElEstadoNoSeActualiza()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _email.Fallar = true;

        var resultado = await _casoDeUso.EjecutarAsync("c1");

        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f1"));
        var item = Assert.Single(resultado.Facturas);
        Assert.False(item.CorreoEnviado);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, item.EstadoNuevo);
        Assert.Contains("SMTP no disponible", item.Error);
    }

    [Fact]
    public async Task ClienteSinFacturasPendientes_DevuelveResultadoVacio()
    {
        var resultado = await _casoDeUso.EjecutarAsync("c1");

        Assert.Equal("Ana", resultado.ClienteNombre);
        Assert.Empty(resultado.Facturas);
        Assert.Empty(_email.Enviados);
    }

    [Fact]
    public async Task ClienteInexistente_DevuelveErrorControlado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => _casoDeUso.EjecutarAsync("no-existe"));
    }

    [Fact]
    public async Task SiOtroProcesoCambioLaFactura_NoSeAvanzaOtroPaso()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        _facturas.SimularCambioConcurrente = true;

        var resultado = await _casoDeUso.EjecutarAsync("c1");

        var item = Assert.Single(resultado.Facturas);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, item.EstadoNuevo);
        Assert.NotNull(item.Error);
    }

    [Fact]
    public async Task ParaFactura_SoloEnviaYAvanzaEsaFactura()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);
        AgregarFactura("f2", EstadoFactura.PrimerRecordatorio);

        var resultado = await _casoDeUso.EjecutarParaFacturaAsync("f1");

        Assert.Equal(EstadoFactura.SegundoRecordatorio, _facturas.EstadoDe("f1"));
        Assert.Equal(EstadoFactura.PrimerRecordatorio, _facturas.EstadoDe("f2"));
        Assert.Single(_email.Enviados);
        var item = Assert.Single(resultado.Facturas);
        Assert.Equal("f1", item.FacturaId);
        Assert.Equal("Ana", resultado.ClienteNombre);
    }

    [Theory]
    [InlineData(EstadoFactura.Activo)]
    [InlineData(EstadoFactura.Desactivado)]
    public async Task ParaFactura_FueraDeRecordatorio_LanzaValidacion_YNoEnviaCorreo(string estado)
    {
        AgregarFactura("f1", estado);

        await Assert.ThrowsAsync<ValidacionException>(() => _casoDeUso.EjecutarParaFacturaAsync("f1"));

        Assert.Empty(_email.Enviados);
        Assert.Equal(estado, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task ElEnvioManual_NoDependeDeLaFechaDeVencimiento()
    {
        // La factura vence dentro de dos meses y aun así el envío manual la procesa.
        AgregarFactura("f1", EstadoFactura.SegundoRecordatorio);

        await _casoDeUso.EjecutarParaFacturaAsync("f1");

        Assert.Equal(EstadoFactura.Desactivado, _facturas.EstadoDe("f1"));
    }

    [Fact]
    public async Task ElEnvioManual_RegistraElDiaDelAviso()
    {
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio);

        await _casoDeUso.EjecutarParaFacturaAsync("f1");

        Assert.Equal(_reloj.Hoy, _facturas.Obtener("f1").FechaUltimoAviso);
    }

    [Fact]
    public async Task ParaFactura_Inexistente_LanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() => _casoDeUso.EjecutarParaFacturaAsync("no-existe"));
    }

    [Fact]
    public async Task ParaTodos_ProcesaCadaCliente_ConSusPropiasFacturas()
    {
        _clientes.Clientes.Add(new Cliente("c2", "Luis", "luis@correo.com"));
        _clientes.Clientes.Add(new Cliente("c3", "Sara", "sara@correo.com"));
        AgregarFactura("f1", EstadoFactura.PrimerRecordatorio, "c1");
        AgregarFactura("f2", EstadoFactura.SegundoRecordatorio, "c2");
        AgregarFactura("f3", EstadoFactura.Activo, "c3");

        var resultados = await _casoDeUso.EjecutarParaTodosAsync();

        Assert.Equal(3, resultados.Count);
        Assert.Equal(2, _email.Enviados.Count);
        Assert.Contains(_email.Enviados, c => c.Para == "ana@correo.com");
        Assert.Contains(_email.Enviados, c => c.Para == "luis@correo.com");
        Assert.Equal(EstadoFactura.Activo, _facturas.EstadoDe("f3"));
    }
}
