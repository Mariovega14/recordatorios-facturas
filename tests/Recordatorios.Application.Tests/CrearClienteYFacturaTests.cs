using Recordatorios.Application.CasosDeUso;
using Recordatorios.Application.Errores;
using Recordatorios.Application.Tests.Fakes;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests;

public class CrearClienteYFacturaTests
{
    private readonly FakeClienteRepository _clientes = new();
    private readonly FakeFacturaRepository _facturas = new();

    [Fact]
    public async Task CrearCliente_GuardaNombreYCorreoNormalizados()
    {
        var cliente = await new CrearCliente(_clientes).EjecutarAsync("  Ana  ", " Ana@Correo.com ");

        Assert.Equal("Ana", cliente.Nombre);
        Assert.Equal("ana@correo.com", cliente.Email);
        Assert.Single(_clientes.Clientes);
    }

    [Theory]
    [InlineData("", "ana@correo.com")]
    [InlineData("Ana", "no-es-un-correo")]
    [InlineData("Ana", "")]
    public async Task CrearCliente_ConDatosInvalidos_LanzaValidacion(string nombre, string email)
    {
        await Assert.ThrowsAsync<ValidacionException>(() => new CrearCliente(_clientes).EjecutarAsync(nombre, email));
    }

    [Fact]
    public async Task CrearCliente_ConCorreoRepetido_LanzaValidacion()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        await Assert.ThrowsAsync<ValidacionException>(() => new CrearCliente(_clientes).EjecutarAsync("Otra", "ana@correo.com"));
    }

    [Fact]
    public async Task CrearFactura_ParaClienteExistente_LaGuarda()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        var factura = await new CrearFactura(_clientes, _facturas)
            .EjecutarAsync("c1", "FAC-9", 150m, EstadoFactura.PrimerRecordatorio);

        Assert.Equal("c1", factura.ClienteId);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, factura.Estado);
        Assert.Single(_facturas.Facturas);
    }

    [Theory]
    [InlineData("", 100, EstadoFactura.Activo)]
    [InlineData("FAC-1", 0, EstadoFactura.Activo)]
    [InlineData("FAC-1", 100, "pagada")]
    public async Task CrearFactura_ConDatosInvalidos_LanzaValidacion(string numero, int valor, string estado)
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        await Assert.ThrowsAsync<ValidacionException>(() =>
            new CrearFactura(_clientes, _facturas).EjecutarAsync("c1", numero, valor, estado));
    }

    [Fact]
    public async Task CrearFactura_ParaClienteInexistente_LanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            new CrearFactura(_clientes, _facturas).EjecutarAsync("no-existe", "FAC-1", 100m, EstadoFactura.Activo));
    }
}
