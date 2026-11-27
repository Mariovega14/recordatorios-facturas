using MongoDB.Bson;
using MongoDB.Driver;
using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Infrastructure.Persistencia;

internal sealed class MongoFacturaRepository(MongoContexto contexto) : IFacturaRepository
{
    private static readonly FilterDefinitionBuilder<FacturaDocumento> Filtro = Builders<FacturaDocumento>.Filter;

    public async Task<Factura?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out var objectId))
        {
            return null;
        }

        var documento = await contexto.Facturas.Find(f => f.Id == objectId).FirstOrDefaultAsync(cancellationToken);
        return documento?.ADominio();
    }

    public Task<IReadOnlyList<Factura>> ObtenerPorClienteAsync(string clienteId, CancellationToken cancellationToken = default) =>
        BuscarAsync(clienteId, null, cancellationToken);

    public async Task<IReadOnlyList<Factura>> BuscarAsync(string? clienteId, string? estado, CancellationToken cancellationToken = default)
    {
        var filtro = Filtro.Empty;

        if (clienteId is not null)
        {
            if (!ObjectId.TryParse(clienteId, out var clienteObjectId))
            {
                return [];
            }
            filtro &= Filtro.Eq(f => f.ClienteId, clienteObjectId);
        }

        if (estado is not null)
        {
            filtro &= Filtro.Eq(f => f.Estado, estado);
        }

        var documentos = await contexto.Facturas.Find(filtro).ToListAsync(cancellationToken);
        return documentos.Select(d => d.ADominio()).ToList();
    }

    public async Task<IReadOnlyList<Factura>> ObtenerCandidatasARevisionAsync(
        IReadOnlyCollection<string> estados, DateTime venceHasta, DateTime hoy, CancellationToken cancellationToken = default)
    {
        var dia = ComoDiaUtc(hoy);
        var filtro =
            Filtro.In(f => f.Estado, estados) &
            Filtro.Lte(f => f.FechaVencimiento, ComoDiaUtc(venceHasta)) &
            (Filtro.Eq(f => f.FechaUltimoAviso, null) | Filtro.Ne(f => f.FechaUltimoAviso, dia));

        var documentos = await contexto.Facturas.Find(filtro).ToListAsync(cancellationToken);
        return documentos.Select(d => d.ADominio()).ToList();
    }

    public async Task<IReadOnlyList<ConteoPorEstado>> ContarPorEstadoAsync(CancellationToken cancellationToken = default)
    {
        // Un solo $group en MongoDB: cantidad por estado y clientes distintos, sin descargar las facturas.
        var pipeline = PipelineDefinition<FacturaDocumento, BsonDocument>.Create(
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$estado" },
                { "cantidad", new BsonDocument("$sum", 1) },
                { "clientes", new BsonDocument("$addToSet", "$clienteId") },
            }));

        var grupos = await contexto.Facturas.Aggregate(pipeline, cancellationToken: cancellationToken).ToListAsync(cancellationToken);

        return grupos
            .Where(g => g["_id"].IsString)
            .Select(g => new ConteoPorEstado(
                g["_id"].AsString,
                g["cantidad"].ToInt32(),
                g["clientes"].AsBsonArray.Select(id => id.ToString()!).ToList()))
            .ToList();
    }

    public async Task<Factura> CrearAsync(NuevaFactura factura, CancellationToken cancellationToken = default)
    {
        var documento = new FacturaDocumento
        {
            Id = ObjectId.GenerateNewId(),
            ClienteId = ObjectId.Parse(factura.ClienteId),
            Numero = factura.Numero,
            Valor = factura.Valor,
            FechaEmision = ComoDiaUtc(factura.FechaEmision),
            FechaVencimiento = ComoDiaUtc(factura.FechaVencimiento),
            Estado = factura.Estado,
        };

        await contexto.Facturas.InsertOneAsync(documento, cancellationToken: cancellationToken);
        return documento.ADominio();
    }

    public async Task<bool> ActualizarEstadoAsync(
        string facturaId, string estadoAnterior, string estadoNuevo, DateTime fechaAviso, CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(facturaId, out var objectId))
        {
            return false;
        }

        // Filtrar también por el estado anterior evita que dos ejecuciones simultáneas avancen la factura dos pasos.
        var filtro = Filtro.Eq(f => f.Id, objectId) & Filtro.Eq(f => f.Estado, estadoAnterior);
        var cambio = Builders<FacturaDocumento>.Update
            .Set(f => f.Estado, estadoNuevo)
            .Set(f => f.FechaUltimoAviso, ComoDiaUtc(fechaAviso));

        var resultado = await contexto.Facturas.UpdateOneAsync(filtro, cambio, cancellationToken: cancellationToken);
        return resultado.ModifiedCount == 1;
    }

    /// <summary>Las fechas de negocio se guardan como medianoche UTC del día calendario.</summary>
    private static DateTime ComoDiaUtc(DateTime fecha) => DateTime.SpecifyKind(fecha.Date, DateTimeKind.Utc);
}
