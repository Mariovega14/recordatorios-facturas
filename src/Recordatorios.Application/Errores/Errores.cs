namespace Recordatorios.Application.Errores;

/// <summary>El recurso pedido no existe. La API lo traduce a 404.</summary>
public sealed class RecursoNoEncontradoException(string mensaje) : Exception(mensaje);

/// <summary>Los datos recibidos no cumplen las reglas. La API lo traduce a 400.</summary>
public sealed class ValidacionException(string mensaje) : Exception(mensaje);
