namespace Recordatorios.Domain;

public sealed class Factura
{
    public Factura(
        string id,
        string clienteId,
        string numero,
        decimal valor,
        DateTime fechaEmision,
        DateTime fechaVencimiento,
        string estado,
        DateTime? fechaUltimoAviso = null)
    {
        Id = id;
        ClienteId = clienteId;
        Numero = numero;
        Valor = valor;
        FechaEmision = fechaEmision;
        FechaVencimiento = fechaVencimiento.Date;
        Estado = estado;
        FechaUltimoAviso = fechaUltimoAviso?.Date;
    }

    public string Id { get; }
    public string ClienteId { get; }
    public string Numero { get; }
    public decimal Valor { get; }
    public DateTime FechaEmision { get; }
    public DateTime FechaVencimiento { get; }
    public string Estado { get; }

    /// <summary>Día en que se envió el último recordatorio; sirve para no enviar más de uno al día.</summary>
    public DateTime? FechaUltimoAviso { get; }

    /// <summary>Días que faltan para el vencimiento: 0 si vence hoy, negativo si ya venció.</summary>
    public int DiasParaVencer(DateTime hoy) => (FechaVencimiento - hoy.Date).Days;

    public bool FueAvisadaEl(DateTime dia) => FechaUltimoAviso == dia.Date;
}
