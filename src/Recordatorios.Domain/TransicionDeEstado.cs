namespace Recordatorios.Domain;

/// <summary>
/// Una fila de la política de recordatorios.
/// </summary>
/// <param name="EstadoActual">Estado en el que debe estar la factura.</param>
/// <param name="EstadoSiguiente">Estado al que pasa después de avisar al cliente.</param>
/// <param name="Mensaje">Texto principal del correo.</param>
/// <param name="DiasAntesDelVencimiento">Cuántos días antes del vencimiento lo dispara la revisión automática.</param>
/// <param name="AnuncioComoProximoPaso">Cómo se anuncia este paso en el correo del paso anterior.</param>
public sealed record TransicionDeEstado(
    string EstadoActual,
    string EstadoSiguiente,
    string Mensaje,
    int DiasAntesDelVencimiento,
    string AnuncioComoProximoPaso);
