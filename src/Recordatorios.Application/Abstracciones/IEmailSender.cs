namespace Recordatorios.Application.Abstracciones;

/// <summary>Envío de correos. La implementación real usa SMTP.</summary>
public interface IEmailSender
{
    /// <summary>Lanza excepción si el correo no sale.</summary>
    Task EnviarAsync(Correo correo, CancellationToken cancellationToken = default);
}

/// <summary>Correo listo para enviar, en texto y HTML.</summary>
public sealed record Correo(string Para, string NombreDestinatario, string Asunto, string CuerpoTexto, string CuerpoHtml);
