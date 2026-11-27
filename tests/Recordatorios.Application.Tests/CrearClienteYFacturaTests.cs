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

    private static readonly DateTime Hoy = new(2026, 12, 1);
    private static readonly DateTime Vence = new(2026, 12, 15);

    private CrearFactura NuevaCrearFactura() => new(_clientes, _facturas, new FakeReloj(Hoy));

    [Fact]
    public async Task CrearFactura_ParaClienteExistente_LaGuardaConEmisionHoyYSuVencimiento()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        var factura = await NuevaCrearFactura().EjecutarAsync("c1", "FAC-9", 150m, Vence, EstadoFactura.PrimerRecordatorio);

        Assert.Equal("c1", factura.ClienteId);
        Assert.Equal(EstadoFactura.PrimerRecordatorio, factura.Estado);
        Assert.Equal(Hoy, factura.FechaEmision);
        Assert.Equal(Vence, factura.FechaVencimiento);
        Assert.Equal(1, _facturas.Cantidad);
    }

    [Fact]
    public async Task CrearFactura_PermiteVencimientoEnElPasado_ParaProbarElFlujo()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        var factura = await NuevaCrearFactura().EjecutarAsync("c1", "FAC-9", 150m, Hoy.AddDays(-5), EstadoFactura.Activo);

        Assert.Equal(Hoy.AddDays(-5), factura.FechaVencimiento);
    }

    [Theory]
    [InlineData("", 100, EstadoFactura.Activo)]
    [InlineData("FAC-1", 0, EstadoFactura.Activo)]
    [InlineData("FAC-1", 100, "pagada")]
    public async Task CrearFactura_ConDatosInvalidos_LanzaValidacion(string numero, int valor, string estado)
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        await Assert.ThrowsAsync<ValidacionException>(() =>
            NuevaCrearFactura().EjecutarAsync("c1", numero, valor, Vence, estado));
    }

    [Fact]
    public async Task CrearFactura_SinFechaDeVencimiento_LanzaValidacion()
    {
        _clientes.Clientes.Add(new Cliente("c1", "Ana", "ana@correo.com"));

        await Assert.ThrowsAsync<ValidacionException>(() =>
            NuevaCrearFactura().EjecutarAsync("c1", "FAC-1", 100m, null, EstadoFactura.Activo));
    }

    [Fact]
    public async Task CrearFactura_ParaClienteInexistente_LanzaNoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            NuevaCrearFactura().EjecutarAsync("no-existe", "FAC-1", 100m, Vence, EstadoFactura.Activo));
    }
}
