using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.CasosDeUso;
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

/// <summary>
/// Repositorio en memoria. Como una base de datos real, entrega copias: un cambio en la entidad
/// solo queda guardado si el caso de uso llama a <see cref="GuardarAvisoAsync"/>.
/// </summary>
public sealed class FakeFacturaRepository : IFacturaRepository
{
    private readonly List<Factura> _guardadas = [];

    /// <summary>Simula que otro proceso cambió la factura justo antes de guardarla.</summary>
    public bool SimularCambioConcurrente { get; set; }

    public void Agregar(Factura factura) => _guardadas.Add(Copia(factura));

    public Factura Obtener(string facturaId) => Copia(_guardadas.Single(f => f.Id == facturaId));

    public string EstadoDe(string facturaId) => Obtener(facturaId).Estado;

    public Task<Factura?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_guardadas.Where(f => f.Id == id).Select(Copia).FirstOrDefault());

    public Task<IReadOnlyList<Factura>> ObtenerPorClienteAsync(string clienteId, CancellationToken cancellationToken = default) =>
        Copias(_guardadas.Where(f => f.ClienteId == clienteId));

    public Task<IReadOnlyList<Factura>> BuscarAsync(string? clienteId, string? estado, CancellationToken cancellationToken = default) =>
        Copias(_guardadas
            .Where(f => clienteId is null || f.ClienteId == clienteId)
            .Where(f => estado is null || f.Estado == estado));

    public Task<IReadOnlyList<Factura>> ObtenerCandidatasARevisionAsync(
        IReadOnlyCollection<string> estados, DateTime venceHasta, DateTime hoy, CancellationToken cancellationToken = default) =>
        Copias(_guardadas
            .Where(f => estados.Contains(f.Estado))
            .Where(f => f.FechaVencimiento <= venceHasta.Date)
            .Where(f => !f.FueAvisadaEl(hoy)));

    public Task<IReadOnlyList<ConteoPorEstado>> ContarPorEstadoAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ConteoPorEstado>>(_guardadas
            .GroupBy(f => f.Estado)
            .Select(g => new ConteoPorEstado(g.Key, g.Count(), g.Select(f => f.ClienteId).Distinct().ToList()))
            .ToList());

    public Task<Factura> CrearAsync(NuevaFactura nueva, CancellationToken cancellationToken = default)
    {
        var factura = new Factura(
            $"f{_guardadas.Count + 1}", nueva.ClienteId, nueva.Numero, nueva.Valor, nueva.FechaEmision, nueva.FechaVencimiento, nueva.Estado);
        _guardadas.Add(factura);
        return Task.FromResult(Copia(factura));
    }

    public Task<bool> GuardarAvisoAsync(Factura factura, string estadoAnterior, CancellationToken cancellationToken = default)
    {
        var indice = _guardadas.FindIndex(f => f.Id == factura.Id && f.Estado == estadoAnterior);
        if (indice < 0 || SimularCambioConcurrente)
        {
            return Task.FromResult(false);
        }

        _guardadas[indice] = Copia(factura);
        return Task.FromResult(true);
    }

    public int Cantidad => _guardadas.Count;

    private static Task<IReadOnlyList<Factura>> Copias(IEnumerable<Factura> facturas) =>
        Task.FromResult<IReadOnlyList<Factura>>(facturas.Select(Copia).ToList());

    private static Factura Copia(Factura f) =>
        new(f.Id, f.ClienteId, f.Numero, f.Valor, f.FechaEmision, f.FechaVencimiento, f.Estado, f.FechaUltimoAviso);
}

/// <summary>Reloj que el test pone en el día que quiera y puede adelantar.</summary>
public sealed class FakeReloj(DateTime hoy) : IReloj
{
    public DateTime Hoy { get; private set; } = hoy.Date;

    public void AvanzarDias(int dias) => Hoy = Hoy.AddDays(dias);

    public void IrA(DateTime dia) => Hoy = dia.Date;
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

/// <summary>Arma los objetos reales de Application con dependencias falsas, igual que el contenedor de DI.</summary>
public static class Componer
{
    public static EnviadorDeRecordatorio Enviador(
        IFacturaRepository facturas, IEmailSender email, IReloj reloj, IPoliticaDeTransicion? politica = null)
    {
        politica ??= new PoliticaDeTransicion();
        return new EnviadorDeRecordatorio(facturas, email, new RedactorDeCorreo(politica), politica, reloj);
    }
}
