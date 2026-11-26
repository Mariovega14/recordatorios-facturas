using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

[ApiController]
[Route("api/recordatorios")]
public sealed class RecordatoriosController : ControllerBase
{
    /// <summary>Ejecuta el proceso de recordatorios para todos los clientes.</summary>
    [HttpPost]
    public async Task<RespuestaApi<IReadOnlyList<ResultadoCliente>>> ProcesarTodos(
        [FromServices] ProcesarRecordatorios casoDeUso, CancellationToken cancellationToken) =>
        RespuestaApi<IReadOnlyList<ResultadoCliente>>.Ok(await casoDeUso.EjecutarParaTodosAsync(cancellationToken));
}
