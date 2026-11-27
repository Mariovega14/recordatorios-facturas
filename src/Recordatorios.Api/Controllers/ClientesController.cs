using Microsoft.AspNetCore.Mvc;
using Recordatorios.Api.Contratos;
using Recordatorios.Application.CasosDeUso;

namespace Recordatorios.Api.Controllers;

[ApiController]
[Route("api/clientes")]
public sealed class ClientesController(
    ListarClientes listarClientes,
    CrearCliente crearCliente,
    CrearFactura crearFactura,
    ProcesarRecordatorios procesarRecordatorios) : ControllerBase
{
    /// <summary>Lista todos los clientes.</summary>
    [HttpGet]
    public async Task<RespuestaApi<IReadOnlyList<ClienteRespuesta>>> Listar(CancellationToken cancellationToken)
    {
        var clientes = await listarClientes.EjecutarAsync(cancellationToken);
        return RespuestaApi<IReadOnlyList<ClienteRespuesta>>.Ok(clientes.Select(ClienteRespuesta.Desde).ToList());
    }

    /// <summary>Crea un cliente para que quien prueba reciba los recordatorios en su propio correo.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<ClienteRespuesta>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(CrearClienteRequest solicitud, CancellationToken cancellationToken)
    {
        var cliente = await crearCliente.EjecutarAsync(solicitud.Nombre, solicitud.Email, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, RespuestaApi<ClienteRespuesta>.Ok(ClienteRespuesta.Desde(cliente)));
    }

    /// <summary>Crea una factura para el cliente.</summary>
    [HttpPost("{id}/facturas")]
    [ProducesResponseType(typeof(RespuestaApi<FacturaCreadaRespuesta>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearFactura(string id, CrearFacturaRequest solicitud, CancellationToken cancellationToken)
    {
        var factura = await crearFactura.EjecutarAsync(
            id, solicitud.Numero, solicitud.Valor, solicitud.FechaVencimiento, solicitud.Estado, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, RespuestaApi<FacturaCreadaRespuesta>.Ok(FacturaCreadaRespuesta.Desde(factura)));
    }

    /// <summary>Ejecuta el proceso de recordatorios para un cliente.</summary>
    [HttpPost("{id}/recordatorios")]
    public async Task<RespuestaApi<ResultadoCliente>> ProcesarRecordatorios(string id, CancellationToken cancellationToken) =>
        RespuestaApi<ResultadoCliente>.Ok(await procesarRecordatorios.EjecutarAsync(id, cancellationToken));
}
