namespace Recordatorios.Domain;

/// <summary>
/// Regla de negocio de los recordatorios: qué estados se revisan, a cuál pasa cada uno
/// y cuándo lo dispara la revisión automática. Los casos de uso dependen de esta abstracción.
/// </summary>
public interface IPoliticaDeTransicion
{
    /// <summary>Estados que el proceso de recordatorios revisa.</summary>
    IReadOnlyCollection<string> EstadosEnRecordatorio { get; }

    /// <summary>El máximo de días antes del vencimiento en que algún paso puede dispararse.</summary>
    int MaximoDiasDeAnticipacion { get; }

    bool RequiereRecordatorio(string estado);

    /// <summary>El paso que corresponde desde un estado, o null si el estado no se revisa.</summary>
    TransicionDeEstado? ObtenerTransicion(string estado);

    /// <summary>
    /// El paso que la revisión automática debe aplicar hoy, o null si todavía no es su día
    /// o si la factura ya recibió un aviso hoy.
    /// </summary>
    TransicionDeEstado? TransicionAutomatica(Factura factura, DateTime hoy);
}
