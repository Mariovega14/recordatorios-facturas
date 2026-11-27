using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

[ApiController]
[Route("api/recordatorios")]
public sealed class RecordatoriosController(ProcesarRecordatorios procesarRecordatorios) : ControllerBase
{
    /// <summary>Ejecuta el proceso de recordatorios para todos los clientes.</summary>
    [HttpPost]
    public async Task<RespuestaApi<IReadOnlyList<ResultadoCliente>>> ProcesarTodos(CancellationToken cancellationToken) =>
        RespuestaApi<IReadOnlyList<ResultadoCliente>>.Ok(await procesarRecordatorios.EjecutarParaTodosAsync(cancellationToken));
}
