using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>Una fila de la tabla de facturas.</summary>
public sealed record FacturaResumen(
    string Id,
    string ClienteId,
    string ClienteNombre,
    string Numero,
    decimal Valor,
    DateTime FechaEmision,
    DateTime FechaVencimiento,
    int DiasParaVencer,
    string Estado,
    bool PuedeAvanzar); // true si se le puede enviar recordatorio

/// <summary>Conteos de todas las facturas, no dependen del filtro.</summary>
public sealed record ResumenGlobal(
    int Total,
    IReadOnlyDictionary<string, int> PorEstado,
    int Pendientes,
    int ClientesConPendientes);

/// <summary>Respuesta de GET /api/facturas.</summary>
public sealed record ResultadoBusquedaFacturas(IReadOnlyList<FacturaResumen> Facturas, ResumenGlobal Resumen);

/// <summary>Datos de la pantalla principal: facturas filtradas + resumen, en una sola consulta.</summary>
public sealed class ObtenerResumenFacturas(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    IPoliticaDeTransicion politica,
    IReloj reloj)
{
    /// <summary>clienteId y estado son opcionales.</summary>
    public async Task<ResultadoBusquedaFacturas> EjecutarAsync(
        string? clienteId, string? estado, CancellationToken cancellationToken = default)
    {
        clienteId = string.IsNullOrWhiteSpace(clienteId) ? null : clienteId.Trim();
        estado = string.IsNullOrWhiteSpace(estado) ? null : estado.Trim();

        if (estado is not null && !EstadoFactura.EsValido(estado))
        {
            throw new ValidacionException($"El estado debe ser uno de: {string.Join(", ", EstadoFactura.Todos)}.");
        }

        // Las 3 consultas van en paralelo.
        var tareaClientes = clientes.ObtenerTodosAsync(cancellationToken);
        var tareaFacturas = facturas.BuscarAsync(clienteId, estado, cancellationToken);
        var tareaConteos = facturas.ContarPorEstadoAsync(cancellationToken);
        await Task.WhenAll(tareaClientes, tareaFacturas, tareaConteos);

        var nombres = tareaClientes.Result.ToDictionary(c => c.Id, c => c.Nombre);
        var hoy = reloj.Hoy;

        var encontradas = tareaFacturas.Result
            .Select(f => new FacturaResumen(
                f.Id,
                f.ClienteId,
                nombres.GetValueOrDefault(f.ClienteId, "Cliente desconocido"),
                f.Numero,
                f.Valor,
                f.FechaEmision,
                f.FechaVencimiento,
                f.DiasParaVencer(hoy),
                f.Estado,
                PuedeAvanzar: politica.RequiereRecordatorio(f.Estado)))
            .OrderBy(f => f.FechaVencimiento)
            .ThenBy(f => f.ClienteNombre)
            .ThenBy(f => f.Numero)
            .ToList();

        return new ResultadoBusquedaFacturas(encontradas, CalcularResumen(tareaConteos.Result));
    }

    private ResumenGlobal CalcularResumen(IReadOnlyList<ConteoPorEstado> conteos)
    {
        // Se incluyen los estados con 0 facturas.
        var porEstado = EstadoFactura.Todos.ToDictionary(e => e, _ => 0);
        foreach (var conteo in conteos)
        {
            porEstado[conteo.Estado] = conteo.Cantidad;
        }

        var pendientes = conteos.Where(c => politica.RequiereRecordatorio(c.Estado)).ToList();

        return new ResumenGlobal(
            Total: conteos.Sum(c => c.Cantidad),
            PorEstado: porEstado,
            Pendientes: pendientes.Sum(c => c.Cantidad),
            ClientesConPendientes: pendientes.SelectMany(c => c.ClienteIds).Distinct().Count());
    }
}
