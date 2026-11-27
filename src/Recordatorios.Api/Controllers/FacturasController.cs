using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

[ApiController]
[Route("api/facturas")]
public sealed class FacturasController(
    ObtenerResumenFacturas obtenerResumen,
    ProcesarRecordatorios procesarRecordatorios) : ControllerBase
{
    /// <summary>
    /// Facturas filtradas por cliente y/o estado, más el resumen global por estado (que no depende de los filtros).
    /// </summary>
    [HttpGet]
    public async Task<RespuestaApi<ResultadoBusquedaFacturas>> Listar(
        [FromQuery] string? clienteId, [FromQuery] string? estado, CancellationToken cancellationToken) =>
        RespuestaApi<ResultadoBusquedaFacturas>.Ok(await obtenerResumen.EjecutarAsync(clienteId, estado, cancellationToken));

    /// <summary>Envía el recordatorio de una factura en primer o segundo recordatorio y avanza su estado.</summary>
    [HttpPost("{id}/recordatorio")]
    public async Task<RespuestaApi<ResultadoCliente>> EnviarRecordatorio(string id, CancellationToken cancellationToken) =>
        RespuestaApi<ResultadoCliente>.Ok(await procesarRecordatorios.EjecutarParaFacturaAsync(id, cancellationToken));
}
