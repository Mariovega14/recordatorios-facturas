namespace Recordatorios.Api.Contratos;

/// <summary>Forma única de todas las respuestas de la API, con éxito o con error.</summary>
public sealed record RespuestaApi<T>(bool Exito, T? Datos, string? Error)
{
    public static RespuestaApi<T> Ok(T datos) => new(true, datos, null);
}

public static class RespuestaApi
{
    public static RespuestaApi<object> Fallo(string error) => new(false, null, error);
}
