using Recordatorios.Application.CasosDeUso;
using Recordatorios.Application.Errores;
using Recordatorios.Application.Tests.Fakes;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

public class ObtenerResumenFacturasTests
{
    private readonly FakeClienteRepository _clientes = new();
    private readonly FakeFacturaRepository _facturas = new();
    private static readonly DateTime Hoy = new(2026, 12, 1);
    private readonly ObtenerResumenFacturas _casoDeUso;

    public ObtenerResumenFacturasTests()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));
        _clientes.Clientes.Add(new Cliente("c2", "Luis", "luis@correo.com"));
        Agregar("f1", "c1", EstadoFactura.PrimerRecordatorio, venceEnDias: 1);
        Agregar("f2", "c1", EstadoFactura.Activo, venceEnDias: 10);
        Agregar("f3", "c2", EstadoFactura.Activo, venceEnDias: 5);
        Agregar("f4", "c2", EstadoFactura.SegundoRecordatorio, venceEnDias: 0);
        _casoDeUso = new ObtenerResumenFacturas(_clientes, _facturas, new PoliticaDeTransicion(), new FakeReloj(Hoy));
    }

    private void Agregar(string id, string clienteId, string estado, int venceEnDias) =>
        _facturas.Agregar(new Factura(
            id, clienteId, $"FAC-{id[1..]}", 10m, Hoy.AddDays(-30), Hoy.AddDays(venceEnDias), estado));

    [Fact]
    public async Task SinFiltros_DevuelveTodasConElNombreDelCliente_OrdenadasPorVencimiento()
    {
        var resultado = await _casoDeUso.EjecutarAsync(null, null);

        Assert.Equal(4, resultado.Facturas.Count);
        Assert.Equal(["f4", "f1", "f3", "f2"], resultado.Facturas.Select(f => f.Id));
        Assert.Equal("Luis", resultado.Facturas[0].ClienteNombre);
    }

    [Fact]
    public async Task CadaFacturaTraeSusDiasParaVencer_YSiPuedeAvanzar()
    {
        _facturas.Agregar(new Factura("f5", "c1", "FAC-5", 10m, Hoy.AddDays(-60), Hoy.AddDays(-3), EstadoFactura.Desactivado));

        var facturas = (await _casoDeUso.EjecutarAsync(null, null)).Facturas;

        Assert.Equal(1, facturas.Single(f => f.Id == "f1").DiasParaVencer);
        Assert.Equal(0, facturas.Single(f => f.Id == "f4").DiasParaVencer);
        Assert.Equal(-3, facturas.Single(f => f.Id == "f5").DiasParaVencer);
        Assert.True(facturas.Single(f => f.Id == "f1").PuedeAvanzar);
        Assert.False(facturas.Single(f => f.Id == "f2").PuedeAvanzar); // activa: fuera del proceso
        Assert.False(facturas.Single(f => f.Id == "f5").PuedeAvanzar);
    }

    [Fact]
    public async Task FiltraPorEstado_PorCliente_YCombinados()
    {
        var porEstado = await _casoDeUso.EjecutarAsync(null, EstadoFactura.Activo);
        var porCliente = await _casoDeUso.EjecutarAsync("c1", null);
        var combinados = await _casoDeUso.EjecutarAsync("c2", EstadoFactura.Activo);

        Assert.Equal(2, porEstado.Facturas.Count);
        Assert.Equal(2, porCliente.Facturas.Count);
        Assert.Equal("FAC-3", Assert.Single(combinados.Facturas).Numero);
    }

    [Fact]
    public async Task FiltrosVacios_DevuelvenTodas()
    {
        var resultado = await _casoDeUso.EjecutarAsync(" ", "");

        Assert.Equal(4, resultado.Facturas.Count);
    }

    [Fact]
    public async Task EstadoDesconocido_LanzaValidacion()
    {
        await Assert.ThrowsAsync<ValidacionException>(() => _casoDeUso.EjecutarAsync(null, "pagada"));
    }

    [Fact]
    public async Task ElResumenCuentaTodasLasFacturas_SinImportarLosFiltros()
    {
        var resultado = await _casoDeUso.EjecutarAsync("c1", EstadoFactura.Activo);

        Assert.Single(resultado.Facturas);
        Assert.Equal(4, resultado.Resumen.Total);
        Assert.Equal(2, resultado.Resumen.PorEstado[EstadoFactura.Activo]);
        Assert.Equal(1, resultado.Resumen.PorEstado[EstadoFactura.PrimerRecordatorio]);
        Assert.Equal(1, resultado.Resumen.PorEstado[EstadoFactura.SegundoRecordatorio]);
        Assert.Equal(0, resultado.Resumen.PorEstado[EstadoFactura.Desactivado]);
    }

    [Fact]
    public async Task ElResumenCuentaPendientesYClientesConPendientesSegunLaPolitica()
    {
        Agregar("f5", "c1", EstadoFactura.SegundoRecordatorio, venceEnDias: 3);

        var resumen = (await _casoDeUso.EjecutarAsync(null, null)).Resumen;

        Assert.Equal(3, resumen.Pendientes);
        Assert.Equal(2, resumen.ClientesConPendientes);
    }
}
