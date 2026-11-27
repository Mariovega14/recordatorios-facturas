namespace Recordatorios.Domain;

/// <summary>Se intentó una operación que rompe una regla del dominio.</summary>
public sealed class ReglaDeNegocioException(string mensaje) : Exception(mensaje);
