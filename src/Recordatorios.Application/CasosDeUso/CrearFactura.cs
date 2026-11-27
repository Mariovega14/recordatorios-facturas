using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

/// <summary>Permite que quien prueba la aplicación cree facturas para su cliente.</summary>
public sealed class CrearFactura(IClienteRepository clientes, IFacturaRepository facturas, IReloj reloj)
{
    public async Task<Factura> EjecutarAsync(
        string clienteId,
        string? numero,
        decimal valor,
        DateTime? fechaVencimiento,
        string? estado,
        CancellationToken cancellationToken = default)
    {
        var numeroLimpio = numero?.Trim();

        if (string.IsNullOrEmpty(numeroLimpio))
        {
            throw new ValidacionException("El número de la factura es obligatorio.");
        }

        if (valor <= 0)
        {
            throw new ValidacionException("El valor debe ser mayor que cero.");
        }

        // Se permiten fechas pasadas a propósito: así quien prueba ve el flujo de vencimiento de inmediato.
        if (fechaVencimiento is null || fechaVencimiento.Value.Year < 2000)
        {
            throw new ValidacionException("La fecha de vencimiento es obligatoria.");
        }

        if (estado is null || !EstadoFactura.Todos.Contains(estado))
        {
            throw new ValidacionException($"El estado debe ser uno de: {string.Join(", ", EstadoFactura.Todos)}.");
        }

        _ = await clientes.ObtenerPorIdAsync(clienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException($"No existe el cliente {clienteId}.");

        return await facturas.CrearAsync(
            new NuevaFactura(clienteId, numeroLimpio, valor, reloj.Hoy, fechaVencimiento.Value.Date, estado),
            cancellationToken);
    }
}
