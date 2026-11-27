using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

public sealed record FacturaResumen(
    string Id,
    string ClienteId,
    string ClienteNombre,
    string Numero,
    decimal Valor,
    DateTime FechaEmision,
    DateTime FechaVencimiento,
    int DiasParaVencer, // según la zona horaria del negocio; negativo si ya venció
    string Estado,
    bool PuedeAvanzar); // tiene un siguiente paso: se le puede enviar un recordatorio manual

/// <summary>Conteos globales de todas las facturas, sin importar los filtros de la búsqueda.</summary>
public sealed record ResumenGlobal(
    int Total,
    IReadOnlyDictionary<string, int> PorEstado,
    int Pendientes,
    int ClientesConPendientes);

/// <summary>Todo lo que la pantalla necesita en una sola respuesta: la tabla filtrada y el resumen global.</summary>
public sealed record ResultadoBusquedaFacturas(IReadOnlyList<FacturaResumen> Facturas, ResumenGlobal Resumen);

/// <summary>Lectura de las facturas con el nombre de su cliente, y resumen por estado, para la interfaz.</summary>
public sealed class ObtenerResumenFacturas(
    IClienteRepository clientes,
    IFacturaRepository facturas,
    IPoliticaDeTransicion politica,
    IReloj reloj)
{
    public async Task<ResultadoBusquedaFacturas> EjecutarAsync(
        string? clienteId, string? estado, CancellationToken cancellationToken = default)
    {
        clienteId = string.IsNullOrWhiteSpace(clienteId) ? null : clienteId.Trim();
        estado = string.IsNullOrWhiteSpace(estado) ? null : estado.Trim();

        if (estado is not null && !EstadoFactura.EsValido(estado))
        {
            throw new ValidacionException($"El estado debe ser uno de: {string.Join(", ", EstadoFactura.Todos)}.");
        }

        // Las 3 consultas son independientes: se lanzan a la vez.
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
        // Todos los estados conocidos aparecen, aunque tengan 0 facturas.
        var porEstado = EstadoFactura.Todos.ToDictionary(e => e, _ => 0);
        foreach (var conteo in conteos)
        {
            porEstado[conteo.Estado] = conteo.Cantidad;
        }

        // Qué cuenta como "pendiente" lo decide la política del dominio, no la interfaz.
        var pendientes = conteos.Where(c => politica.RequiereRecordatorio(c.Estado)).ToList();

        return new ResumenGlobal(
            Total: conteos.Sum(c => c.Cantidad),
            PorEstado: porEstado,
            Pendientes: pendientes.Sum(c => c.Cantidad),
            ClientesConPendientes: pendientes.SelectMany(c => c.ClienteIds).Distinct().Count());
    }
}
