using Recordatorios.Domain;

namespace Recordatorios.Application.Abstracciones;

/// <summary>Implementado en Infrastructure con MongoDB.</summary>
public interface IFacturaRepository
{
    Task<Factura?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Factura>> ObtenerPorClienteAsync(string clienteId, CancellationToken cancellationToken = default);

    /// <summary>Filtros opcionales, null = sin filtro.</summary>
    Task<IReadOnlyList<Factura>> BuscarAsync(string? clienteId, string? estado, CancellationToken cancellationToken = default);

    /// <summary>Facturas en esos estados, que vencen hasta venceHasta y que no se avisaron hoy.</summary>
    Task<IReadOnlyList<Factura>> ObtenerCandidatasARevisionAsync(
        IReadOnlyCollection<string> estados, DateTime venceHasta, DateTime hoy, CancellationToken cancellationToken = default);

    /// <summary>Cantidad de facturas y clientes por estado.</summary>
    Task<IReadOnlyList<ConteoPorEstado>> ContarPorEstadoAsync(CancellationToken cancellationToken = default);

    Task<Factura> CrearAsync(NuevaFactura factura, CancellationToken cancellationToken = default);

    /// <summary>Solo guarda si la factura sigue en estadoAnterior. Devuelve false si otro proceso ya la cambió.</summary>
    Task<bool> GuardarAvisoAsync(Factura factura, string estadoAnterior, CancellationToken cancellationToken = default);
}

public sealed record ConteoPorEstado(string Estado, int Cantidad, IReadOnlyCollection<string> ClienteIds);

/// <summary>Datos para crear una factura.</summary>
public sealed record NuevaFactura(
    string ClienteId, string Numero, decimal Valor, DateTime FechaEmision, DateTime FechaVencimiento, string Estado);
