namespace Recordatorios.Domain;

/// <summary>
/// Una fila de la política: desde qué estado se parte, a cuál se pasa, qué mensaje recibe el cliente,
/// cuántos días antes del vencimiento se dispara de forma automática y cómo se le anuncia al cliente
/// cuando es el próximo paso.
/// </summary>
public sealed record TransicionDeEstado(
    string EstadoActual,
    string EstadoSiguiente,
    string Mensaje,
    int DiasAntesDelVencimiento,
    string AnuncioComoProximoPaso);
