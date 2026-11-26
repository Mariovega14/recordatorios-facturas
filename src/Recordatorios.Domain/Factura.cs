namespace Recordatorios.Domain;

public sealed class Factura
{
    public Factura(string id, string clienteId, string numero, decimal valor, DateTime fechaEmision, string estado)
    {
        Id = id;
        ClienteId = clienteId;
        Numero = numero;
        Valor = valor;
        FechaEmision = fechaEmision;
        Estado = estado;
    }

    public string Id { get; }
    public string ClienteId { get; }
    public string Numero { get; }
    public decimal Valor { get; }
    public DateTime FechaEmision { get; }
    public string Estado { get; }
}
