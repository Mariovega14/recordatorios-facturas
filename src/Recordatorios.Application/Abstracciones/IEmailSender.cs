namespace Recordatorios.Application.Abstracciones;

public interface IEmailSender
{
    // Lanza excepción si el correo no sale.
    Task EnviarAsync(Correo correo, CancellationToken cancellationToken = default);
}

public sealed record Correo(string Para, string NombreDestinatario, string Asunto, string CuerpoTexto, string CuerpoHtml);
