using System.Diagnostics.CodeAnalysis;

namespace Recordatorios.Domain;

/// <summary>Estados posibles, escritos igual que en el enunciado.</summary>
public static class EstadoFactura
{
    public const string Activo = "activo";
    public const string PrimerRecordatorio = "primerrecordatorio";
    public const string SegundoRecordatorio = "segundorecordatorio";
    public const string Desactivado = "desactivado";

    public static IReadOnlyList<string> Todos { get; } =
        [Activo, PrimerRecordatorio, SegundoRecordatorio, Desactivado];

    public static bool EsValido([NotNullWhen(true)] string? estado) => estado is not null && Todos.Contains(estado);
}
