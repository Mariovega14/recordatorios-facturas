namespace Recordatorios.Application.Errores;

// La API la devuelve como 404.
public sealed class RecursoNoEncontradoException(string mensaje) : Exception(mensaje);

// La API la devuelve como 400.
public sealed class ValidacionException(string mensaje) : Exception(mensaje);
