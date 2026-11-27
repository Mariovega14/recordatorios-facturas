namespace Recordatorios.Infrastructure.Email;

/// <summary>Sección "Smtp". Usuario y Password van en user-secrets.</summary>
public sealed class SmtpOptions
{
    public const string Seccion = "Smtp";

    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string Usuario { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string RemitenteNombre { get; set; } = "Recordatorios de facturas";

    /// <summary>Vacío = se usa Usuario.</summary>
    public string RemitenteEmail { get; set; } = string.Empty;
}
