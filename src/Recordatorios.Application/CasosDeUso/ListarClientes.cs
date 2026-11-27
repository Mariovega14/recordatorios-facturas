using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

// Clientes ordenados por nombre, para el filtro de la pantalla.
public sealed class ListarClientes(IClienteRepository clientes)
{
    public async Task<IReadOnlyList<Cliente>> EjecutarAsync(CancellationToken cancellationToken = default) =>
        (await clientes.ObtenerTodosAsync(cancellationToken)).OrderBy(c => c.Nombre).ToList();
}
