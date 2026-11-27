namespace Recordatorios.Application.Abstracciones;

/// <summary>
/// Fecha de hoy según la zona horaria del negocio. Se abstrae para poder probar
/// "qué pasa dentro de N días" sin esperar ni depender del reloj del servidor.
/// </summary>
public interface IReloj
{
    DateTime Hoy { get; }
}
