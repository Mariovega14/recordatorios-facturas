namespace Recordatorios.Domain;

/// <summary>La API la devuelve como 409.</summary>
public sealed class ReglaDeNegocioException(string mensaje) : Exception(mensaje);
