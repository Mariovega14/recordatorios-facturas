using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>Revisión diaria: avanza las facturas según los días que faltan para vencer. Máximo un aviso por factura al día, así que se puede correr varias veces.</summary>
public sealed class RevisarVencimientos(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    EnviadorDeRecordatorio enviador,
    IPoliticaDeTransicion politica,
    IReloj reloj)
{
    /// <summary>Devuelve solo los clientes que recibieron algún aviso.</summary>
    public async Task<IReadOnlyList<ResultadoCliente>> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var hoy = reloj.Hoy;

        // Mongo filtra lo grueso y la política decide.
        var candidatas = await facturas.ObtenerCandidatasARevisionAsync(
            politica.EstadosEnRecordatorio,
            venceHasta: hoy.AddDays(politica.MaximoDiasDeAnticipacion),
            hoy,
            cancellationToken);

        var aAvanzar = candidatas.Where(f => politica.TransicionAutomatica(f, hoy) is not null).ToList();
        if (aAvanzar.Count == 0)
        {
            return [];
        }

        var clientesPorId = (await clientes.ObtenerTodosAsync(cancellationToken)).ToDictionary(c => c.Id);
        var resultados = new List<ResultadoCliente>();

        foreach (var facturasDelCliente in aAvanzar.GroupBy(f => f.ClienteId))
        {
            if (!clientesPorId.TryGetValue(facturasDelCliente.Key, out var cliente))
            {
                continue;
            }

            var resultadosDelCliente = new List<ResultadoFactura>();
            foreach (var factura in facturasDelCliente)
            {
                resultadosDelCliente.Add(await enviador.EnviarAsync(cliente, factura, cancellationToken));
            }

            resultados.Add(new ResultadoCliente(cliente.Id, cliente.Nombre, resultadosDelCliente));
        }

        return resultados;
    }
}
