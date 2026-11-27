using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>
/// Revisión automática diaria de las facturas en primer o segundo recordatorio: según los días que faltan para
/// el vencimiento, envía el aviso que corresponde y avanza un paso. Nunca envía más de un aviso por factura al día,
/// así que ejecutarla varias veces es seguro.
/// </summary>
public sealed class RevisarVencimientos(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    EnviadorDeRecordatorio enviador,
    IPoliticaDeTransicion politica,
    IReloj reloj)
{
    public async Task<IReadOnlyList<ResultadoCliente>> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var hoy = reloj.Hoy;

        // La base devuelve solo las candidatas; la política decide cuáles avanzan de verdad.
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
