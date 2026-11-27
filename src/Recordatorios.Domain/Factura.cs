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

    // Se usa para no avisar dos veces el mismo día.
    public DateTime? FechaUltimoAviso { get; private set; }

    // 0 = vence hoy, negativo = ya venció.
    public int DiasParaVencer(DateTime hoy) => (FechaVencimiento - hoy.Date).Days;

    public bool FueAvisadaEl(DateTime dia) => FechaUltimoAviso == dia.Date;

    // Se llama después de enviar el correo: pasa al siguiente estado y guarda el día del aviso.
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
