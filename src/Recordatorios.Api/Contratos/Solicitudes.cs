namespace Recordatorios.Api.Contratos;

public sealed record CrearClienteRequest(string? Nombre, string? Email);

public sealed record CrearFacturaRequest(string? Numero, decimal Valor, DateTime? FechaVencimiento, string? Estado);
