namespace Recordatorios.Application.Errores;

/// <summary>La API la devuelve como 404.</summary>
public sealed class RecursoNoEncontradoException(string mensaje) : Exception(mensaje);

/// <summary>La API la devuelve como 400.</summary>
public sealed class ValidacionException(string mensaje) : Exception(mensaje);
