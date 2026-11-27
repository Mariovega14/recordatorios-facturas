using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

/// <summary>Revisión por fecha de vencimiento.</summary>
[ApiController]
[Route("api/vencimientos")]
public sealed class VencimientosController(RevisarVencimientos revisarVencimientos) : ControllerBase
{
    /// <summary>Revisión diaria de vencimientos (la llama el cron).</summary>
    [HttpPost("revisar")]
    public async Task<RespuestaApi<IReadOnlyList<ResultadoCliente>>> Revisar(CancellationToken cancellationToken) =>
        RespuestaApi<IReadOnlyList<ResultadoCliente>>.Ok(await revisarVencimientos.EjecutarAsync(cancellationToken));
}
