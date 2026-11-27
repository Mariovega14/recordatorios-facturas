namespace Recordatorios.Domain;

/// <summary>Los pasos están en una tabla; para agregar uno basta con otra fila.</summary>
public sealed class PoliticaDeTransicion : IPoliticaDeTransicion
{
    /// <summary>Los dos pasos que pide el enunciado.</summary>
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

    /// <summary>Para usar otra tabla de pasos (se usa en los tests).</summary>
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
