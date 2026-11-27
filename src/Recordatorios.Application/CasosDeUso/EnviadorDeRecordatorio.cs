using Recordatorios.Application.Abstracciones;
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
/// Envía el recordatorio de una factura y, solo si el correo salió, avanza su estado y registra el día del aviso.
/// Lo usan tanto los botones manuales como la revisión automática de vencimientos.
/// </summary>
public sealed class EnviadorDeRecordatorio(IFacturaRepository facturas, IEmailSender emailSender, IReloj reloj)
{
    public async Task<ResultadoFactura> EnviarAsync(
        Cliente cliente, Factura factura, TransicionDeEstado transicion, CancellationToken cancellationToken = default)
    {
        var hoy = reloj.Hoy;

        try
        {
            await emailSender.EnviarAsync(RedactorDeCorreo.Redactar(cliente, factura, transicion, hoy), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return SinCambio(factura, correoEnviado: false, $"No se pudo enviar el correo: {ex.Message}");
        }

        var actualizada = await facturas.ActualizarEstadoAsync(
            factura.Id, factura.Estado, transicion.EstadoSiguiente, hoy, cancellationToken);

        return actualizada
            ? new ResultadoFactura(factura.Id, factura.Numero, factura.Estado, transicion.EstadoSiguiente, true, null)
            : SinCambio(factura, correoEnviado: true, "La factura cambió de estado durante el proceso y no se avanzó.");
    }

    private static ResultadoFactura SinCambio(Factura factura, bool correoEnviado, string error) =>
        new(factura.Id, factura.Numero, factura.Estado, factura.Estado, correoEnviado, error);
}
