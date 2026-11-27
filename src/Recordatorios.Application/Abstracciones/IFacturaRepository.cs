using Recordatorios.Domain;

namespace Recordatorios.Application.Abstracciones;

// Implementado en Infrastructure con MongoDB.
public interface IFacturaRepository
{
    Task<Factura?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Factura>> ObtenerPorClienteAsync(string clienteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Factura>> BuscarAsync(string? clienteId, string? estado, CancellationToken cancellationToken = default);

    // Facturas en esos estados, que vencen hasta venceHasta y que no se avisaron hoy.
    Task<IReadOnlyList<Factura>> ObtenerCandidatasARevisionAsync(
        IReadOnlyCollection<string> estados, DateTime venceHasta, DateTime hoy, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConteoPorEstado>> ContarPorEstadoAsync(CancellationToken cancellationToken = default);

    Task<Factura> CrearAsync(NuevaFactura factura, CancellationToken cancellationToken = default);

    // Solo guarda si la factura sigue en estadoAnterior. Devuelve false si otro proceso ya la cambió.
    Task<bool> GuardarAvisoAsync(Factura factura, string estadoAnterior, CancellationToken cancellationToken = default);
}

public sealed record ConteoPorEstado(string Estado, int Cantidad, IReadOnlyCollection<string> ClienteIds);

public sealed record NuevaFactura(
    string ClienteId, string Numero, decimal Valor, DateTime FechaEmision, DateTime FechaVencimiento, string Estado);
