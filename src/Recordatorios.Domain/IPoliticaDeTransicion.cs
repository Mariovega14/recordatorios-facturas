namespace Recordatorios.Domain;

// Define qué estados reciben recordatorio y a qué estado pasa cada uno.
public interface IPoliticaDeTransicion
{
    IReadOnlyCollection<string> EstadosEnRecordatorio { get; }

    // Lo máximo que se adelanta un paso respecto al vencimiento.
    int MaximoDiasDeAnticipacion { get; }

    bool RequiereRecordatorio(string estado);

    // null si el estado no recibe recordatorio.
    TransicionDeEstado? ObtenerTransicion(string estado);

    // Paso que toca hoy en la revisión diaria, o null si aún no toca o ya se avisó hoy.
    TransicionDeEstado? TransicionAutomatica(Factura factura, DateTime hoy);
}
