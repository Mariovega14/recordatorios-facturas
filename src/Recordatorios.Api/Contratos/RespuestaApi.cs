namespace Recordatorios.Api.Contratos;

/// <summary>Todas las respuestas usan este formato.</summary>
public sealed record RespuestaApi<T>(bool Exito, T? Datos, string? Error)
{
    public static RespuestaApi<T> Ok(T datos) => new(true, datos, null);
}

/// <summary>Atajo para las respuestas con error.</summary>
public static class RespuestaApi
{
    public static RespuestaApi<object> Fallo(string error) => new(false, null, error);
}
