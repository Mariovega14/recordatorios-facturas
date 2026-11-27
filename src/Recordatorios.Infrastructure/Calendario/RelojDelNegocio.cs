using Microsoft.Extensions.Options;
using Recordatorios.Application.Abstracciones;

namespace Recordatorios.Infrastructure.Calendario;

public sealed class CalendarioOptions
{
    public const string Seccion = "Calendario";

    /// <summary>Zona horaria en la que se cuentan los días de vencimiento (IANA).</summary>
    public string ZonaHoraria { get; set; } = "America/Bogota";
}

/// <summary>
/// "Hoy" en la zona horaria del negocio. Sin esto, un servidor en UTC cambiaría de día
/// a las 7:00 p. m. hora de Colombia y adelantaría los avisos.
/// </summary>
internal sealed class RelojDelNegocio(TimeProvider tiempo, IOptions<CalendarioOptions> opciones) : IReloj
{
    private readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById(opciones.Value.ZonaHoraria);

    public DateTime Hoy => TimeZoneInfo.ConvertTime(tiempo.GetUtcNow(), _zona).Date;
}
