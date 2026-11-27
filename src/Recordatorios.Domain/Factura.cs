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
        if (!EstadoFactura.EsValido(estado))
        {
            throw new ReglaDeNegocioException($"El estado \"{estado}\" no es un estado de factura válido.");
        }

        Id = id;
        ClienteId = clienteId;
        Numero = numero;
        Valor = valor;
        FechaEmision = fechaEmision.Date;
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
    public string Estado { get; private set; }

    /// <summary>Día en que se envió el último recordatorio; sirve para no enviar más de uno al día.</summary>
    public DateTime? FechaUltimoAviso { get; private set; }

    /// <summary>Días que faltan para el vencimiento: 0 si vence hoy, negativo si ya venció.</summary>
    public int DiasParaVencer(DateTime hoy) => (FechaVencimiento - hoy.Date).Days;

    public bool FueAvisadaEl(DateTime dia) => FechaUltimoAviso == dia.Date;

    /// <summary>
    /// Registra que el cliente ya fue avisado: la factura avanza al estado siguiente de la transición
    /// y guarda el día del aviso. Solo acepta una transición que parta de su estado actual.
    /// </summary>
    public void RegistrarAviso(TransicionDeEstado transicion, DateTime dia)
    {
        if (transicion.EstadoActual != Estado)
        {
            throw new ReglaDeNegocioException(
                $"La factura {Numero} está en \"{Estado}\" y no puede aplicar un paso que parte de \"{transicion.EstadoActual}\".");
        }

        Estado = transicion.EstadoSiguiente;
        FechaUltimoAviso = dia.Date;
    }
}
