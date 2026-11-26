namespace Recordatorios.Domain;

/// <summary>
/// Regla de negocio de los recordatorios expresada como tabla.
/// Agregar un nuevo recordatorio es añadir una fila, sin modificar el caso de uso.
/// </summary>
public static class PoliticaDeTransicion
{
    private static readonly IReadOnlyDictionary<string, TransicionDeEstado> Transiciones =
        new TransicionDeEstado[]
        {
            new(EstadoFactura.PrimerRecordatorio, EstadoFactura.SegundoRecordatorio,
                "La factura ha pasado a segundo recordatorio"),
            new(EstadoFactura.SegundoRecordatorio, EstadoFactura.Desactivado,
                "La factura va a ser desactivada"),
        }.ToDictionary(t => t.EstadoActual);

    public static bool RequiereRecordatorio(string estado) => Transiciones.ContainsKey(estado);

    public static TransicionDeEstado? ObtenerTransicion(string estado) =>
        Transiciones.GetValueOrDefault(estado);
}
