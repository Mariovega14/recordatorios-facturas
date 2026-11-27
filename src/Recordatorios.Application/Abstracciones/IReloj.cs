namespace Recordatorios.Application.Abstracciones;

/// <summary>Fecha de hoy en la zona horaria del negocio. En los tests se reemplaza para mover los días.</summary>
public interface IReloj
{
    DateTime Hoy { get; }
}
