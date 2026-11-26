using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Application.CasosDeUso;

public sealed class ListarClientes(IClienteRepository clientes)
{
    public async Task<IReadOnlyList<Cliente>> EjecutarAsync(CancellationToken cancellationToken = default) =>
        (await clientes.ObtenerTodosAsync(cancellationToken)).OrderBy(c => c.Nombre).ToList();
}
