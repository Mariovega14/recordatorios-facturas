using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

public sealed record ResultadoFactura(
    string FacturaId,
    string Numero,
    string EstadoAnterior,
    string EstadoNuevo,
    bool CorreoEnviado,
    string? Error);

public sealed record ResultadoCliente(
    string ClienteId,
    string ClienteNombre,
    IReadOnlyList<ResultadoFactura> Facturas);

/// <summary>
/// Envía el recordatorio de una factura y, solo si el correo salió, registra el aviso en la factura y lo persiste.
/// Lo usan tanto los envíos manuales como la revisión automática de vencimientos.
/// </summary>
public sealed class EnviadorDeRecordatorio(
    IFacturaRepository facturas,
    IEmailSender emailSender,
    RedactorDeCorreo redactor,
    IPoliticaDeTransicion politica,
    IReloj reloj)
{
    public async Task<ResultadoFactura> EnviarAsync(Cliente cliente, Factura factura, CancellationToken cancellationToken = default)
    {
        var transicion = politica.ObtenerTransicion(factura.Estado)
            ?? throw new ValidacionException(
                $"La factura {factura.Numero} está en estado \"{factura.Estado}\": solo se envían recordatorios a facturas en primer o segundo recordatorio.");

        var hoy = reloj.Hoy;
        var estadoAnterior = factura.Estado;

        try
        {
            await emailSender.EnviarAsync(redactor.Redactar(cliente, factura, transicion, hoy), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return SinCambio(factura, correoEnviado: false, $"No se pudo enviar el correo: {ex.Message}");
        }

        factura.RegistrarAviso(transicion, hoy);
        var guardada = await facturas.GuardarAvisoAsync(factura, estadoAnterior, cancellationToken);

        return guardada
            ? new ResultadoFactura(factura.Id, factura.Numero, estadoAnterior, factura.Estado, CorreoEnviado: true, Error: null)
            : new ResultadoFactura(factura.Id, factura.Numero, estadoAnterior, estadoAnterior, CorreoEnviado: true,
                "La factura cambió de estado durante el proceso y no se avanzó.");
    }

    private static ResultadoFactura SinCambio(Factura factura, bool correoEnviado, string error) =>
        new(factura.Id, factura.Numero, factura.Estado, factura.Estado, correoEnviado, error);
}
