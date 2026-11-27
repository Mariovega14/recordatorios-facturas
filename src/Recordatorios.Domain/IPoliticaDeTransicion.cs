namespace Recordatorios.Domain;

/// <summary>Define qué estados reciben recordatorio y a qué estado pasa cada uno.</summary>
public interface IPoliticaDeTransicion
{
    /// <summary>Estados que se revisan.</summary>
    IReadOnlyCollection<string> EstadosEnRecordatorio { get; }

    /// <summary>Lo máximo que se adelanta un paso respecto al vencimiento.</summary>
    int MaximoDiasDeAnticipacion { get; }

    /// <summary>True si el estado recibe recordatorio.</summary>
    bool RequiereRecordatorio(string estado);

    /// <summary>null si el estado no recibe recordatorio.</summary>
    TransicionDeEstado? ObtenerTransicion(string estado);

    /// <summary>Paso que toca hoy en la revisión diaria, o null si aún no toca o ya se avisó hoy.</summary>
    TransicionDeEstado? TransicionAutomatica(Factura factura, DateTime hoy);
}
