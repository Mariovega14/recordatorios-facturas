using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Domain;

namespace Recordatorios.Api.Controllers;

[ApiController]
[Route("api/clientes")]
public sealed class ClientesController : ControllerBase
{
    /// <summary>Lista todos los clientes.</summary>
    [HttpGet]
    public async Task<RespuestaApi<IReadOnlyList<Cliente>>> Listar(
        [FromServices] ListarClientes casoDeUso, CancellationToken cancellationToken) =>
        RespuestaApi<IReadOnlyList<Cliente>>.Ok(await casoDeUso.EjecutarAsync(cancellationToken));

    /// <summary>Crea un cliente para que quien prueba reciba los recordatorios en su propio correo.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(
        CrearClienteRequest solicitud, [FromServices] CrearCliente casoDeUso, CancellationToken cancellationToken)
    {
        var cliente = await casoDeUso.EjecutarAsync(solicitud.Nombre, solicitud.Email, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, RespuestaApi<Cliente>.Ok(cliente));
    }

    /// <summary>Crea una factura para el cliente.</summary>
    [HttpPost("{id}/facturas")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearFactura(
        string id, CrearFacturaRequest solicitud, [FromServices] CrearFactura casoDeUso, CancellationToken cancellationToken)
    {
        var factura = await casoDeUso.EjecutarAsync(
            id, solicitud.Numero, solicitud.Valor, solicitud.FechaVencimiento, solicitud.Estado, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, RespuestaApi<Factura>.Ok(factura));
    }

    /// <summary>Ejecuta el proceso de recordatorios para un cliente.</summary>
    [HttpPost("{id}/recordatorios")]
    public async Task<RespuestaApi<ResultadoCliente>> ProcesarRecordatorios(
        string id, [FromServices] ProcesarRecordatorios casoDeUso, CancellationToken cancellationToken) =>
        RespuestaApi<ResultadoCliente>.Ok(await casoDeUso.EjecutarAsync(id, cancellationToken));
}
