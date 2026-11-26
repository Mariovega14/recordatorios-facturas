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
/// Envía un recordatorio por cada factura pendiente del cliente y avanza su estado
/// solo después de confirmar el envío del correo.
/// </summary>
public sealed class ProcesarRecordatorios(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    IEmailSender emailSender)
{
    public async Task<ResultadoCliente> EjecutarAsync(string clienteId, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerPorIdAsync(clienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente {clienteId}.");

        return await ProcesarClienteAsync(cliente, cancellationToken);
    }

    /// <summary>Envía el recordatorio de una sola factura y avanza su estado.</summary>
    public async Task<ResultadoCliente> EjecutarParaFacturaAsync(string facturaId, CancellationToken cancellationToken = default)
    {
        var factura = await facturas.ObtenerPorIdAsync(facturaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe la factura {facturaId}.");

        var transicion = PoliticaDeTransicion.ObtenerTransicion(factura.Estado)
            ?? throw new ValidacionException(
                $"La factura {factura.Numero} está en estado \"{factura.Estado}\" y no requiere recordatorio.");

        var cliente = await clientes.ObtenerPorIdAsync(factura.ClienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente de la factura {factura.Numero}.");

        var resultado = await ProcesarFacturaAsync(cliente, factura, transicion, cancellationToken);
        return new ResultadoCliente(cliente.Id, cliente.Nombre, [resultado]);
    }

    public async Task<IReadOnlyList<ResultadoCliente>> EjecutarParaTodosAsync(CancellationToken cancellationToken = default)
    {
        var resultados = new List<ResultadoCliente>();
        foreach (var cliente in await clientes.ObtenerTodosAsync(cancellationToken))
        {
            resultados.Add(await ProcesarClienteAsync(cliente, cancellationToken));
        }
        return resultados;
    }

    private async Task<ResultadoCliente> ProcesarClienteAsync(Cliente cliente, CancellationToken cancellationToken)
    {
        var facturasDelCliente = await facturas.ObtenerPorClienteAsync(cliente.Id, cancellationToken);
        var resultados = new List<ResultadoFactura>();

        foreach (var factura in facturasDelCliente)
        {
            var transicion = PoliticaDeTransicion.ObtenerTransicion(factura.Estado);
            if (transicion is null)
            {
                continue;
            }

            resultados.Add(await ProcesarFacturaAsync(cliente, factura, transicion, cancellationToken));
        }

        return new ResultadoCliente(cliente.Id, cliente.Nombre, resultados);
    }

    private async Task<ResultadoFactura> ProcesarFacturaAsync(
        Cliente cliente, Factura factura, TransicionDeEstado transicion, CancellationToken cancellationToken)
    {
        try
        {
            await emailSender.EnviarAsync(RedactorDeCorreo.Redactar(cliente, factura, transicion), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return SinCambio(factura, correoEnviado: false, $"No se pudo enviar el correo: {ex.Message}");
        }

        var actualizada = await facturas.ActualizarEstadoAsync(
            factura.Id, factura.Estado, transicion.EstadoSiguiente, cancellationToken);

        return actualizada
            ? new ResultadoFactura(factura.Id, factura.Numero, factura.Estado, transicion.EstadoSiguiente, true, null)
            : SinCambio(factura, correoEnviado: true, "La factura cambió de estado durante el proceso y no se avanzó.");
    }

    private static ResultadoFactura SinCambio(Factura factura, bool correoEnviado, string error) =>
        new(factura.Id, factura.Numero, factura.Estado, factura.Estado, correoEnviado, error);
}
