using Recordatorios.Domain;

namespace Recordatorios.Application.Abstracciones;

/// <summary>Implementado en Infrastructure con MongoDB.</summary>
public interface IClienteRepository
{
    Task<Cliente?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default);

    Task<Cliente?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Cliente>> ObtenerTodosAsync(CancellationToken cancellationToken = default);

    Task<Cliente> CrearAsync(string nombre, string email, CancellationToken cancellationToken = default);
}
