namespace Recordatorios.Domain;

// La API la devuelve como 409.
public sealed class ReglaDeNegocioException(string mensaje) : Exception(mensaje);
