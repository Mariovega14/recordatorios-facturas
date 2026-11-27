namespace Recordatorios.Domain;

/// <summary>
/// Política de recordatorios expresada como tabla. Solo se revisan los estados del enunciado:
/// "primerrecordatorio" pasa a "segundorecordatorio" y "segundorecordatorio" pasa a "desactivado".
/// Agregar o mover un paso es cambiar una fila, sin modificar los casos de uso.
/// </summary>
public sealed class PoliticaDeTransicion : IPoliticaDeTransicion
{
    public static IReadOnlyList<TransicionDeEstado> TablaDelEnunciado { get; } =
    [
        new(EstadoFactura.PrimerRecordatorio, EstadoFactura.SegundoRecordatorio,
            Mensaje: "La factura ha pasado a segundo recordatorio",
            DiasAntesDelVencimiento: 1,
            AnuncioComoProximoPaso: "la factura pasará a segundo recordatorio"),
        new(EstadoFactura.SegundoRecordatorio, EstadoFactura.Desactivado,
            Mensaje: "La factura va a ser desactivada",
            DiasAntesDelVencimiento: 0,
            AnuncioComoProximoPaso: "la factura será desactivada"),
    ];

    private readonly IReadOnlyDictionary<string, TransicionDeEstado> _transiciones;

    public PoliticaDeTransicion() : this(TablaDelEnunciado)
    {
    }

    public PoliticaDeTransicion(IEnumerable<TransicionDeEstado> filas)
    {
        _transiciones = filas.ToDictionary(t => t.EstadoActual);
        EstadosEnRecordatorio = _transiciones.Keys.ToList();
        MaximoDiasDeAnticipacion = _transiciones.Count == 0 ? 0 : _transiciones.Values.Max(t => t.DiasAntesDelVencimiento);
    }

    public IReadOnlyCollection<string> EstadosEnRecordatorio { get; }

    public int MaximoDiasDeAnticipacion { get; }

    public bool RequiereRecordatorio(string estado) => _transiciones.ContainsKey(estado);

    public TransicionDeEstado? ObtenerTransicion(string estado) => _transiciones.GetValueOrDefault(estado);

    public TransicionDeEstado? TransicionAutomatica(Factura factura, DateTime hoy)
    {
        var transicion = ObtenerTransicion(factura.Estado);
        if (transicion is null || factura.FueAvisadaEl(hoy))
        {
            return null;
        }

        return factura.DiasParaVencer(hoy) <= transicion.DiasAntesDelVencimiento ? transicion : null;
    }
}
