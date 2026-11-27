using Microsoft.Extensions.Options;
using Recordatorios.Application.Abstracciones;

namespace Recordatorios.Infrastructure.Calendario;

/// <summary>Sección "Calendario" del appsettings.</summary>
public sealed class CalendarioOptions
{
    public const string Seccion = "Calendario";

    /// <summary>Nombre IANA, ej. America/Bogota.</summary>
    public string ZonaHoraria { get; set; } = "America/Bogota";
}

/// <summary>Hoy en la zona configurada. Con la hora UTC del servidor el día cambiaría a las 7 p. m. en Colombia.</summary>
internal sealed class RelojDelNegocio(TimeProvider tiempo, IOptions<CalendarioOptions> opciones) : IReloj
{
    private readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById(opciones.Value.ZonaHoraria);

    public DateTime Hoy => TimeZoneInfo.ConvertTime(tiempo.GetUtcNow(), _zona).Date;
}
