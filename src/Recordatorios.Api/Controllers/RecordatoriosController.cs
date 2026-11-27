using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

/// <summary>Envío a todos los clientes.</summary>
[ApiController]
[Route("api/recordatorios")]
public sealed class RecordatoriosController(ProcesarRecordatorios procesarRecordatorios) : ControllerBase
{
    /// <summary>Envía los recordatorios de todos los clientes.</summary>
    [HttpPost]
    public async Task<RespuestaApi<IReadOnlyList<ResultadoCliente>>> ProcesarTodos(CancellationToken cancellationToken) =>
        RespuestaApi<IReadOnlyList<ResultadoCliente>>.Ok(await procesarRecordatorios.EjecutarParaTodosAsync(cancellationToken));
}
