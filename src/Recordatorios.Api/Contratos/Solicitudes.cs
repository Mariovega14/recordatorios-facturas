namespace Recordatorios.Api.Contratos;

/// <summary>Cuerpo de POST /api/clientes.</summary>
public sealed record CrearClienteRequest(string? Nombre, string? Email);

/// <summary>Cuerpo de POST /api/clientes/{id}/facturas.</summary>
public sealed record CrearFacturaRequest(string? Numero, decimal Valor, DateTime? FechaVencimiento, string? Estado);
