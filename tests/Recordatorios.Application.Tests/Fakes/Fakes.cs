using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.Tests.Fakes;

public sealed class FakeClienteRepository : IClienteRepository
{
    public List<Cliente> Clientes { get; } = [];

    public Task<Cliente?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Clientes.FirstOrDefault(c => c.Id == id));

    public Task<Cliente?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Clientes.FirstOrDefault(c => c.Email == email));

    public Task<IReadOnlyList<Cliente>> ObtenerTodosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Cliente>>(Clientes.ToList());

    public Task<Cliente> CrearAsync(string nombre, string email, CancellationToken cancellationToken = default)
    {
        var cliente = new Cliente($"c{Clientes.Count + 1}", nombre, email);
        Clientes.Add(cliente);
        return Task.FromResult(cliente);
    }
}

public sealed class FakeFacturaRepository : IFacturaRepository
{
    public List<Factura> Facturas { get; } = [];

    /// <summary>Simula que otro proceso cambió la factura justo antes de actualizarla.</summary>
    public bool SimularCambioConcurrente { get; set; }

    public Task<Factura?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Facturas.FirstOrDefault(f => f.Id == id));

    public Task<IReadOnlyList<Factura>> ObtenerPorClienteAsync(string clienteId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Factura>>(Facturas.Where(f => f.ClienteId == clienteId).ToList());

    public Task<IReadOnlyList<Factura>> BuscarAsync(string? clienteId, string? estado, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Factura>>(Facturas
            .Where(f => clienteId is null || f.ClienteId == clienteId)
            .Where(f => estado is null || f.Estado == estado)
            .ToList());

    public Task<IReadOnlyList<Factura>> ObtenerCandidatasARevisionAsync(
        IReadOnlyCollection<string> estados, DateTime venceHasta, DateTime hoy, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Factura>>(Facturas
            .Where(f => estados.Contains(f.Estado))
            .Where(f => f.FechaVencimiento <= venceHasta.Date)
            .Where(f => !f.FueAvisadaEl(hoy))
            .ToList());

    public Task<IReadOnlyList<ConteoPorEstado>> ContarPorEstadoAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ConteoPorEstado>>(Facturas
            .GroupBy(f => f.Estado)
            .Select(g => new ConteoPorEstado(g.Key, g.Count(), g.Select(f => f.ClienteId).Distinct().ToList()))
            .ToList());

    public Task<Factura> CrearAsync(NuevaFactura nueva, CancellationToken cancellationToken = default)
    {
        var factura = new Factura(
            $"f{Facturas.Count + 1}", nueva.ClienteId, nueva.Numero, nueva.Valor, nueva.FechaEmision, nueva.FechaVencimiento, nueva.Estado);
        Facturas.Add(factura);
        return Task.FromResult(factura);
    }

    public Task<bool> ActualizarEstadoAsync(
        string facturaId, string estadoAnterior, string estadoNuevo, DateTime fechaAviso, CancellationToken cancellationToken = default)
    {
        var indice = Facturas.FindIndex(f => f.Id == facturaId && f.Estado == estadoAnterior);
        if (indice < 0 || SimularCambioConcurrente)
        {
            return Task.FromResult(false);
        }

        var f = Facturas[indice];
        Facturas[indice] = new Factura(f.Id, f.ClienteId, f.Numero, f.Valor, f.FechaEmision, f.FechaVencimiento, estadoNuevo, fechaAviso);
        return Task.FromResult(true);
    }

    public Factura Obtener(string facturaId) => Facturas.Single(f => f.Id == facturaId);

    public string EstadoDe(string facturaId) => Obtener(facturaId).Estado;
}

/// <summary>Reloj que el test pone en el día que quiera y puede adelantar.</summary>
public sealed class FakeReloj(DateTime hoy) : IReloj
{
    public DateTime Hoy { get; private set; } = hoy.Date;

    public void AvanzarDias(int dias) => Hoy = Hoy.AddDays(dias);
}

public sealed class FakeEmailSender : IEmailSender
{
    public List<Correo> Enviados { get; } = [];

    public bool Fallar { get; set; }

    public Task EnviarAsync(Correo correo, CancellationToken cancellationToken = default)
    {
        if (Fallar)
        {
            throw new InvalidOperationException("SMTP no disponible");
        }

        Enviados.Add(correo);
        return Task.CompletedTask;
    }
}
