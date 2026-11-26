using Recordatorios.Application.CasosDeUso;
using Recordatorios.Application.Errores;
using Recordatorios.Application.Tests.Fakes;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

public class ObtenerResumenFacturasTests
{
    private readonly FakeClienteRepository _clientes = new();
    private readonly FakeFacturaRepository _facturas = new();
    private readonly ObtenerResumenFacturas _casoDeUso;

    public ObtenerResumenFacturasTests()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));
        _clientes.Clientes.Add(new Cliente("c2", "Luis", "luis@correo.com"));
        _facturas.Facturas.Add(new Factura("f1", "c1", "FAC-1", 10m, DateTime.Today, EstadoFactura.PrimerRecordatorio));
        _facturas.Facturas.Add(new Factura("f2", "c1", "FAC-2", 20m, DateTime.Today, EstadoFactura.Activo));
        _facturas.Facturas.Add(new Factura("f3", "c2", "FAC-3", 30m, DateTime.Today, EstadoFactura.Activo));
        _facturas.Facturas.Add(new Factura("f4", "c2", "FAC-4", 40m, DateTime.Today, EstadoFactura.SegundoRecordatorio));
        _casoDeUso = new ObtenerResumenFacturas(_clientes, _facturas);
    }

    [Fact]
    public async Task SinFiltros_DevuelveTodasConElNombreDelCliente()
    {
        var resultado = await _casoDeUso.EjecutarAsync(null, null);

        Assert.Equal(4, resultado.Facturas.Count);
        Assert.Equal("Ana", resultado.Facturas[0].ClienteNombre);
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
        _facturas.Facturas.Add(new Factura("f5", "c1", "FAC-5", 50m, DateTime.Today, EstadoFactura.SegundoRecordatorio));

        var resumen = (await _casoDeUso.EjecutarAsync(null, null)).Resumen;

        Assert.Equal(3, resumen.Pendientes);
        Assert.Equal(2, resumen.ClientesConPendientes);
    }
}
