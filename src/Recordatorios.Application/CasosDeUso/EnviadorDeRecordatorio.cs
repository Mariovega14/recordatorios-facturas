using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>Lo que pasó con una factura: si salió el correo y el estado antes y después.</summary>
public sealed record ResultadoFactura(
    string FacturaId,
    string Numero,
    string EstadoAnterior,
    string EstadoNuevo,
    bool CorreoEnviado,
    string? Error);

/// <summary>Resultados de las facturas de un cliente.</summary>
public sealed record ResultadoCliente(
    string ClienteId,
    string ClienteNombre,
    IReadOnlyList<ResultadoFactura> Facturas);

/// <summary>Envía el correo de una factura y, si salió bien, cambia el estado. Lo usan el envío manual y la revisión diaria.</summary>
public sealed class EnviadorDeRecordatorio(
    IFacturaRepository facturas,
    IEmailSender emailSender,
    RedactorDeCorreo redactor,
    IPoliticaDeTransicion politica,
    IReloj reloj)
{
    /// <summary>Lanza ValidacionException si la factura no está en primer o segundo recordatorio.</summary>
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
            // Si el correo falla la factura no se toca.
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
