using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>
/// Envío manual de recordatorios: avanza un paso con su correo aunque no se haya cumplido la fecha.
/// El envío masivo (todos o por cliente) revisa solo los estados que pide el enunciado.
/// </summary>
public sealed class ProcesarRecordatorios(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    EnviadorDeRecordatorio enviador)
{
    public async Task<ResultadoCliente> EjecutarAsync(string clienteId, CancellationToken cancellationToken = default)
    {
        var cliente = await clientes.ObtenerPorIdAsync(clienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente {clienteId}.");

        return await ProcesarClienteAsync(cliente, cancellationToken);
    }

    /// <summary>Envía el recordatorio de una sola factura y la avanza un paso, en cualquier estado que tenga siguiente paso.</summary>
    public async Task<ResultadoCliente> EjecutarParaFacturaAsync(string facturaId, CancellationToken cancellationToken = default)
    {
        var factura = await facturas.ObtenerPorIdAsync(facturaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe la factura {facturaId}.");

        var transicion = PoliticaDeTransicion.ObtenerTransicion(factura.Estado)
            ?? throw new ValidacionException(
                $"La factura {factura.Numero} está en estado \"{factura.Estado}\" y no tiene un siguiente paso.");

        var cliente = await clientes.ObtenerPorIdAsync(factura.ClienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente de la factura {factura.Numero}.");

        var resultado = await enviador.EnviarAsync(cliente, factura, transicion, cancellationToken);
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

        foreach (var factura in facturasDelCliente.Where(f => PoliticaDeTransicion.RequiereRecordatorio(f.Estado)))
        {
            var transicion = PoliticaDeTransicion.ObtenerTransicion(factura.Estado)!;
            resultados.Add(await enviador.EnviarAsync(cliente, factura, transicion, cancellationToken));
        }

        return new ResultadoCliente(cliente.Id, cliente.Nombre, resultados);
    }
}
