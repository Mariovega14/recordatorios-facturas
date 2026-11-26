using System.Globalization;
using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>
/// Arma el correo de recordatorio. El formato de valor y fecha es fijo (es-CO)
/// para que no dependa de la configuración regional del servidor.
/// </summary>
public static class RedactorDeCorreo
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CO");

    public static Correo Redactar(Cliente cliente, Factura factura, TransicionDeEstado transicion)
    {
        var valor = FormatearValor(factura.Valor);
        var fecha = factura.FechaEmision.ToString("d 'de' MMMM 'de' yyyy", Cultura);

        var texto =
            $"Hola {cliente.Nombre},\r\n\r\n" +
            $"{transicion.Mensaje}.\r\n\r\n" +
            $"Factura: {factura.Numero}\r\n" +
            $"Valor: {valor}\r\n" +
            $"Fecha de emisión: {fecha}\r\n\r\n" +
            "Si ya realizaste el pago, por favor ignora este mensaje.\r\n";

        var html = $"""
            <!doctype html>
            <html lang="es">
            <body style="margin:0;padding:24px;background:#f4f5f7;font-family:Segoe UI,Helvetica,Arial,sans-serif;color:#1f2933;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #e1e4e8;border-radius:6px;">
                <tr><td style="background:#1f2933;color:#ffffff;padding:16px 24px;font-size:16px;font-weight:600;border-radius:6px 6px 0 0;">Recordatorio de factura</td></tr>
                <tr><td style="padding:24px;">
                  <p style="margin:0 0 16px;">Hola {Html(cliente.Nombre)},</p>
                  <p style="margin:0 0 20px;font-size:16px;font-weight:600;">{Html(transicion.Mensaje)}.</p>
                  <table role="presentation" cellpadding="0" cellspacing="0" style="width:100%;border-collapse:collapse;font-size:14px;">
                    <tr><td style="padding:8px 0;color:#616e7c;border-bottom:1px solid #e1e4e8;">Factura</td><td style="padding:8px 0;text-align:right;border-bottom:1px solid #e1e4e8;">{Html(factura.Numero)}</td></tr>
                    <tr><td style="padding:8px 0;color:#616e7c;border-bottom:1px solid #e1e4e8;">Valor</td><td style="padding:8px 0;text-align:right;border-bottom:1px solid #e1e4e8;">{Html(valor)}</td></tr>
                    <tr><td style="padding:8px 0;color:#616e7c;">Fecha de emisión</td><td style="padding:8px 0;text-align:right;">{Html(fecha)}</td></tr>
                  </table>
                  <p style="margin:24px 0 0;color:#616e7c;font-size:13px;">Si ya realizaste el pago, por favor ignora este mensaje.</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        return new Correo(
            Para: cliente.Email,
            NombreDestinatario: cliente.Nombre,
            Asunto: $"Recordatorio de la factura {factura.Numero}",
            CuerpoTexto: texto,
            CuerpoHtml: html);
    }

    /// <summary>Pesos colombianos sin decimales, por ejemplo "$ 1.500.000".</summary>
    public static string FormatearValor(decimal valor) =>
        "$ " + valor.ToString("#,0", Cultura);

    /// <summary>Escapa solo los caracteres especiales de HTML; las tildes viajan tal cual en UTF-8.</summary>
    private static string Html(string texto) => texto
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")
        .Replace("'", "&#39;");
}
