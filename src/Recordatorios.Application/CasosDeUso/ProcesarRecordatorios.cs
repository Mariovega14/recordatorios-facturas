using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>Proceso del enunciado (envío manual): toma las facturas en primer o segundo recordatorio, envía el correo y avanza el estado. No mira la fecha de vencimiento.</summary>
public sealed class ProcesarRecordatorios(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    EnviadorDeRecordatorio enviador,
    IPoliticaDeTransicion politica)
{
    /// <summary>Envía los recordatorios de un cliente.</summary>
    public async Task<ResultadoCliente> EjecutarAsync(string clienteId, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerPorIdAsync(clienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente {clienteId}.");

        return await ProcesarClienteAsync(cliente, cancellationToken);
    }

    /// <summary>Botón "Enviar recordatorio" de una fila.</summary>
    public async Task<ResultadoCliente> EjecutarParaFacturaAsync(string facturaId, CancellationToken cancellationToken = default)
    {
        var factura = await facturas.ObtenerPorIdAsync(facturaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe la factura {facturaId}.");

        var cliente = await clientes.ObtenerPorIdAsync(factura.ClienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente de la factura {factura.Numero}.");

        var resultado = await enviador.EnviarAsync(cliente, factura, cancellationToken);
        return new ResultadoCliente(cliente.Id, cliente.Nombre, [resultado]);
    }

    /// <summary>Envía los recordatorios de todos los clientes.</summary>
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

        foreach (var factura in facturasDelCliente.Where(f => politica.RequiereRecordatorio(f.Estado)))
        {
            resultados.Add(await enviador.EnviarAsync(cliente, factura, cancellationToken));
        }

        return new ResultadoCliente(cliente.Id, cliente.Nombre, resultados);
    }
}
