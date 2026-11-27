namespace Recordatorios.Application.Abstracciones;

// Fecha de hoy en la zona horaria del negocio. En los tests se reemplaza para mover los días.
public interface IReloj
{
    DateTime Hoy { get; }
}
