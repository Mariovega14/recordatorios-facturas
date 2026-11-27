using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

[ApiController]
[Route("api/vencimientos")]
public sealed class VencimientosController : ControllerBase
{
    /// <summary>
    /// Revisión automática: envía los avisos que tocan hoy según los días para el vencimiento.
    /// La llama el cron diario y el botón "Revisar vencimientos ahora". Envía máximo un aviso por factura al día.
    /// </summary>
    [HttpPost("revisar")]
    public async Task<RespuestaApi<IReadOnlyList<ResultadoCliente>>> Revisar(
        [FromServices] RevisarVencimientos casoDeUso, CancellationToken cancellationToken) =>
        RespuestaApi<IReadOnlyList<ResultadoCliente>>.Ok(await casoDeUso.EjecutarAsync(cancellationToken));
}
