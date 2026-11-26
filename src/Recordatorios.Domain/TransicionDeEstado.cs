namespace Recordatorios.Domain;

/// <summary>
/// Una fila de la política: desde qué estado se parte, a cuál se pasa y qué aviso recibe el cliente.
/// </summary>
public sealed record TransicionDeEstado(string EstadoActual, string EstadoSiguiente, string Mensaje);
