using Recordatorios.Domain;

namespace Recordatorios.Application.Abstracciones;

public interface IFacturaRepository
{
    Task<Factura?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Factura>> ObtenerPorClienteAsync(string clienteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Factura>> BuscarAsync(string? clienteId, string? estado, CancellationToken cancellationToken = default);

    /// <summary>
    /// Facturas que la revisión automática podría avanzar hoy: en alguno de <paramref name="estados"/>,
    /// que vencen a más tardar <paramref name="venceHasta"/> y que no recibieron aviso el día <paramref name="hoy"/>.
    /// </summary>
    Task<IReadOnlyList<Factura>> ObtenerCandidatasARevisionAsync(
        IReadOnlyCollection<string> estados, DateTime venceHasta, DateTime hoy, CancellationToken cancellationToken = default);

    /// <summary>Cuántas facturas hay en cada estado y de qué clientes, sin traer las facturas completas.</summary>
    Task<IReadOnlyList<ConteoPorEstado>> ContarPorEstadoAsync(CancellationToken cancellationToken = default);

    Task<Factura> CrearAsync(NuevaFactura factura, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cambia el estado y registra el día del aviso, solo si la factura sigue en <paramref name="estadoAnterior"/>.
    /// Devuelve false si otro proceso ya la cambió, lo que evita avanzarla dos pasos.
    /// </summary>
    Task<bool> ActualizarEstadoAsync(
        string facturaId, string estadoAnterior, string estadoNuevo, DateTime fechaAviso, CancellationToken cancellationToken = default);
}

public sealed record ConteoPorEstado(string Estado, int Cantidad, IReadOnlyCollection<string> ClienteIds);

public sealed record NuevaFactura(
    string ClienteId, string Numero, decimal Valor, DateTime FechaEmision, DateTime FechaVencimiento, string Estado);
