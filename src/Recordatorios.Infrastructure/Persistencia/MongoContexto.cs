using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Recordatorios.Infrastructure.Persistencia;

/// <summary>Acceso a las colecciones.</summary>
internal sealed class MongoContexto
{
    public MongoContexto(IOptions<MongoDbOptions> opciones)
    {
        var client = new MongoClient(opciones.Value.ConnectionString);
        var database = client.GetDatabase(opciones.Value.DatabaseName);

        Clientes = database.GetCollection<ClienteDocumento>("clientes");
        Facturas = database.GetCollection<FacturaDocumento>("facturas");
    }

    public IMongoCollection<ClienteDocumento> Clientes { get; }
    public IMongoCollection<FacturaDocumento> Facturas { get; }
}
