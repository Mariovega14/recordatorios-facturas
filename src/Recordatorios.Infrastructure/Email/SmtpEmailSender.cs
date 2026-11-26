using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Recordatorios.Application.Abstracciones;

namespace Recordatorios.Infrastructure.Email;

internal sealed class SmtpEmailSender(IOptions<SmtpOptions> opciones) : IEmailSender
{
    public async Task EnviarAsync(Correo correo, CancellationToken cancellationToken = default)
    {
        var config = opciones.Value;
        var remitente = string.IsNullOrWhiteSpace(config.RemitenteEmail) ? config.Usuario : config.RemitenteEmail;

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(config.RemitenteNombre, remitente));
        mensaje.To.Add(new MailboxAddress(correo.NombreDestinatario, correo.Para));
        mensaje.Subject = correo.Asunto;
        mensaje.Body = CrearCuerpo(correo);

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(config.Host, config.Port, SecureSocketOptions.StartTls, cancellationToken);
        await smtp.AuthenticateAsync(config.Usuario, config.Password, cancellationToken);
        await smtp.SendAsync(new SendRequest(mensaje), cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
    }

    /// <summary>
    /// multipart/alternative con texto plano y HTML, ambos en UTF-8 explícito
    /// para que las tildes y la ñ lleguen bien en cualquier cliente de correo.
    /// </summary>
    private static MimeEntity CrearCuerpo(Correo correo)
    {
        var texto = new TextPart("plain");
        texto.SetText(System.Text.Encoding.UTF8, correo.CuerpoTexto);

        var html = new TextPart("html");
        html.SetText(System.Text.Encoding.UTF8, correo.CuerpoHtml);

        return new MultipartAlternative { texto, html };
    }
}
