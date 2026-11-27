namespace Recordatorios.Domain;

/// <summary>
/// Regla de negocio de los recordatorios expresada como tabla. Cada fila dice a qué estado se pasa,
/// qué mensaje recibe el cliente y cuántos días antes del vencimiento se dispara sola.
/// Agregar o mover un paso es cambiar una fila, sin modificar los casos de uso.
/// </summary>
public static class PoliticaDeTransicion
{
    private static readonly IReadOnlyDictionary<string, TransicionDeEstado> Transiciones =
        new TransicionDeEstado[]
        {
            new(EstadoFactura.Activo, EstadoFactura.PrimerRecordatorio,
                Mensaje: "Tu factura está próxima a vencer",
                DiasAntesDelVencimiento: 2,
                AnuncioComoProximoPaso: "recibirás el primer recordatorio"),
            new(EstadoFactura.PrimerRecordatorio, EstadoFactura.SegundoRecordatorio,
                Mensaje: "La factura ha pasado a segundo recordatorio",
                DiasAntesDelVencimiento: 1,
                AnuncioComoProximoPaso: "la factura pasará a segundo recordatorio"),
            new(EstadoFactura.SegundoRecordatorio, EstadoFactura.Desactivado,
                Mensaje: "La factura va a ser desactivada",
                DiasAntesDelVencimiento: 0,
                AnuncioComoProximoPaso: "la factura será desactivada"),
        }.ToDictionary(t => t.EstadoActual);

    /// <summary>
    /// Estados que el proceso de recordatorios del enunciado debe revisar: "primerrecordatorio" y "segundorecordatorio".
    /// </summary>
    public static bool RequiereRecordatorio(string estado) => EstadoFactura.EnRecordatorio.Contains(estado);

    /// <summary>Siguiente paso desde un estado, o null si no hay más pasos.</summary>
    public static TransicionDeEstado? ObtenerTransicion(string estado) =>
        Transiciones.GetValueOrDefault(estado);

    /// <summary>
    /// Si la revisión automática debe avanzar la factura hoy: tiene un siguiente paso, ya se llegó
    /// al día de ese paso y todavía no recibió aviso hoy (máximo un aviso por factura al día).
    /// </summary>
    public static TransicionDeEstado? TransicionAutomatica(Factura factura, DateTime hoy)
    {
        var transicion = ObtenerTransicion(factura.Estado);
        if (transicion is null || factura.FueAvisadaEl(hoy))
        {
            return null;
        }

        return factura.DiasParaVencer(hoy) <= transicion.DiasAntesDelVencimiento ? transicion : null;
    }

    /// <summary>El máximo de días antes del vencimiento en que algún paso puede dispararse.</summary>
    public static int MaximoDiasDeAnticipacion { get; } = Transiciones.Values.Max(t => t.DiasAntesDelVencimiento);

    /// <summary>Estados desde los que la revisión automática puede avanzar.</summary>
    public static IReadOnlyCollection<string> EstadosConSiguientePaso { get; } = Transiciones.Keys.ToList();
}
