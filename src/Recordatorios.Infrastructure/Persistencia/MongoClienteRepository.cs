using MongoDB.Bson;
using MongoDB.Driver;
using Recordatorios.Application.Abstracciones;
using Recordatorios.Application.Errores;
using Recordatorios.Domain;

namespace Recordatorios.Infrastructure.Persistencia;

/// <summary>Clientes guardados en MongoDB.</summary>
internal sealed class MongoClienteRepository(MongoContexto contexto) : IClienteRepository
{
    public async Task<Cliente?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out var objectId))
        {
            return null;
        }

        var documento = await contexto.Clientes.Find(c => c.Id == objectId).FirstOrDefaultAsync(cancellationToken);
        return documento?.ADominio();
    }

    public async Task<Cliente?> ObtenerPorEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var documento = await contexto.Clientes.Find(c => c.Email == email).FirstOrDefaultAsync(cancellationToken);
        return documento?.ADominio();
    }

    public async Task<IReadOnlyList<Cliente>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        var documentos = await contexto.Clientes.Find(FilterDefinition<ClienteDocumento>.Empty).ToListAsync(cancellationToken);
        return documentos.Select(d => d.ADominio()).ToList();
    }

    public async Task<Cliente> CrearAsync(string nombre, string email, CancellationToken cancellationToken = default)
    {
        var documento = new ClienteDocumento { Id = ObjectId.GenerateNewId(), Nombre = nombre, Email = email };
        try
        {
            await contexto.Clientes.InsertOneAsync(documento, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            // Correo repetido (índice único).
            throw new ValidacionException("Ya existe un cliente con ese correo.");
        }

        return documento.ADominio();
    }
}
