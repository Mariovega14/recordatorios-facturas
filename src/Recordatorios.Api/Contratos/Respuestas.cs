using Recordatorios.Domain;

namespace Recordatorios.Api.Contratos;

/// <summary>Cliente que devuelve la API (no se expone la entidad del dominio).</summary>
public sealed record ClienteRespuesta(string Id, string Nombre, string Email)
{
    public static ClienteRespuesta Desde(Cliente cliente) => new(cliente.Id, cliente.Nombre, cliente.Email);
}

/// <summary>Factura recién creada.</summary>
public sealed record FacturaCreadaRespuesta(
    string Id,
    string ClienteId,
    string Numero,
    decimal Valor,
    DateTime FechaEmision,
    DateTime FechaVencimiento,
    string Estado)
{
    public static FacturaCreadaRespuesta Desde(Factura factura) =>
        new(factura.Id, factura.ClienteId, factura.Numero, factura.Valor, factura.FechaEmision, factura.FechaVencimiento, factura.Estado);
}
