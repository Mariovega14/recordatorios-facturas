using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Recordatorios.Domain;

namespace Recordatorios.Infrastructure.Persistencia;

/// <summary>Colección "clientes".</summary>
internal sealed class ClienteDocumento
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Convierte el documento en la entidad del dominio.</summary>
    public Cliente ADominio() => new(Id.ToString(), Nombre, Email);
}

/// <summary>Colección "facturas".</summary>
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

    [BsonElement("fechaVencimiento")]
    public DateTime FechaVencimiento { get; set; }

    [BsonElement("estado")]
    public string Estado { get; set; } = string.Empty;

    [BsonElement("fechaUltimoAviso")]
    [BsonIgnoreIfNull]
    public DateTime? FechaUltimoAviso { get; set; }

    /// <summary>Convierte el documento en la entidad del dominio.</summary>
    public Factura ADominio() =>
        new(
            Id.ToString(),
            ClienteId.ToString(),
            Numero,
            Valor,
            ComoFecha(FechaEmision),
            ComoFecha(FechaVencimiento),
            Estado,
            FechaUltimoAviso is { } aviso ? ComoFecha(aviso) : null);

    /// <summary>Las fechas están guardadas a medianoche UTC.</summary>
    private static DateTime ComoFecha(DateTime valor) => DateTime.SpecifyKind(valor.Date, DateTimeKind.Utc);
}
