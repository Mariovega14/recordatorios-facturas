namespace Recordatorios.Domain;

/// <summary>
/// Estados de una factura, guardados exactamente como los escribe el enunciado.
/// </summary>
public static class EstadoFactura
{
    public const string Activo = "activo";
    public const string PrimerRecordatorio = "primerrecordatorio";
    public const string SegundoRecordatorio = "segundorecordatorio";
    public const string Desactivado = "desactivado";

    public static IReadOnlyList<string> Todos { get; } =
        [Activo, PrimerRecordatorio, SegundoRecordatorio, Desactivado];

    /// <summary>Los 2 estados que el enunciado manda revisar y que el envío masivo procesa.</summary>
    public static IReadOnlyList<string> EnRecordatorio { get; } = [PrimerRecordatorio, SegundoRecordatorio];
}
