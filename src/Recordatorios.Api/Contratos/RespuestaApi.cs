namespace Recordatorios.Api.Contratos;

// Todas las respuestas usan este formato.
public sealed record RespuestaApi<T>(bool Exito, T? Datos, string? Error)
{
    public static RespuestaApi<T> Ok(T datos) => new(true, datos, null);
}

public static class RespuestaApi
{
    public static RespuestaApi<object> Fallo(string error) => new(false, null, error);
}
