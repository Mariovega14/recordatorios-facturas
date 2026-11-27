namespace Recordatorios.Domain;

// Un paso de la política. AnuncioComoProximoPaso es el texto que usa el correo anterior
// para avisar lo que viene.
public sealed record TransicionDeEstado(
    string EstadoActual,
    string EstadoSiguiente,
    string Mensaje,
    int DiasAntesDelVencimiento,
    string AnuncioComoProximoPaso);
