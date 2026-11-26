namespace Recordatorios.Application.Abstracciones;

public interface IEmailSender
{
    /// <summary>Envía el correo. Lanza una excepción si no se pudo enviar.</summary>
    Task EnviarAsync(Correo correo, CancellationToken cancellationToken = default);
}

/// <summary>Correo listo para enviar, con su versión en texto plano y en HTML.</summary>
public sealed record Correo(string Para, string NombreDestinatario, string Asunto, string CuerpoTexto, string CuerpoHtml);
