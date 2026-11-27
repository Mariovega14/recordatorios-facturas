using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>
/// Revisión automática diaria: según los días que faltan para el vencimiento, envía el aviso que corresponde
/// y avanza un paso. Nunca envía más de un aviso por factura al día, así que ejecutarla varias veces es seguro.
/// </summary>
public sealed class RevisarVencimientos(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    EnviadorDeRecordatorio enviador,
    IReloj reloj)
{
    public async Task<IReadOnlyList<ResultadoCliente>> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var hoy = reloj.Hoy;

        // La base devuelve solo las candidatas; la política decide cuáles avanzan de verdad.
        var candidatas = await facturas.ObtenerCandidatasARevisionAsync(
            PoliticaDeTransicion.EstadosConSiguientePaso,
            venceHasta: hoy.AddDays(PoliticaDeTransicion.MaximoDiasDeAnticipacion),
            hoy,
            cancellationToken);

        var aAvanzar = candidatas
            .Select(f => (Factura: f, Transicion: PoliticaDeTransicion.TransicionAutomatica(f, hoy)))
            .Where(x => x.Transicion is not null)
            .ToList();

        if (aAvanzar.Count == 0)
        {
            return [];
        }

        var clientesPorId = (await clientes.ObtenerTodosAsync(cancellationToken)).ToDictionary(c => c.Id);
        var resultados = new List<ResultadoCliente>();

        foreach (var grupo in aAvanzar.GroupBy(x => x.Factura.ClienteId))
        {
            if (!clientesPorId.TryGetValue(grupo.Key, out var cliente))
            {
                continue;
            }

            var resultadosDelCliente = new List<ResultadoFactura>();
            foreach (var (factura, transicion) in grupo)
            {
                resultadosDelCliente.Add(await enviador.EnviarAsync(cliente, factura, transicion!, cancellationToken));
            }

            resultados.Add(new ResultadoCliente(cliente.Id, cliente.Nombre, resultadosDelCliente));
        }

        return resultados;
    }
}
