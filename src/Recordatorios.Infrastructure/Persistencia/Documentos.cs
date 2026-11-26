using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Recordatorios.Domain;

namespace Recordatorios.Infrastructure.Persistencia;

/// <summary>Forma en que un cliente se guarda en la colección "clientes".</summary>
internal sealed class ClienteDocumento
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    public Cliente ADominio() => new(Id.ToString(), Nombre, Email);
}

/// <summary>Forma en que una factura se guarda en la colección "facturas".</summary>
internal sealed class FacturaDocumento
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("clienteId")]
    public ObjectId ClienteId { get; set; }

    [BsonElement("numero")]
    public string Numero { get; set; } = string.Empty;

    [BsonElement("valor")]
    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Valor { get; set; }

    [BsonElement("fechaEmision")]
    public DateTime FechaEmision { get; set; }

    [BsonElement("estado")]
    public string Estado { get; set; } = string.Empty;

    public Factura ADominio() =>
        new(Id.ToString(), ClienteId.ToString(), Numero, Valor, DateTime.SpecifyKind(FechaEmision, DateTimeKind.Utc), Estado);
}
