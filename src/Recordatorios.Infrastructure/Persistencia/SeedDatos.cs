using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Recordatorios.Domain;

namespace Recordatorios.Infrastructure.Persistencia;

public sealed class SeedOptions
{
    public const string Seccion = "Seed";

    /// <summary>
    /// Correos de los 3 clientes de prueba. Se pueden cambiar para recibir los recordatorios.
    /// Empieza vacío a propósito: el binder de configuración agrega a los arrays en vez de reemplazarlos,
    /// así que un valor por defecto aquí dejaría los correos configurados detrás de los de ejemplo.
    /// </summary>
    public string[] Correos { get; set; } = [];
}

/// <summary>
/// Crea los índices y, si la base está vacía, inserta 3 clientes con facturas que cubren los 4 estados.
/// </summary>
internal sealed class SeedDatos(MongoContexto contexto, IOptions<SeedOptions> opciones, ILogger<SeedDatos> logger) : ISeedDatos
{
    public async Task EjecutarAsync(CancellationToken cancellationToken = default)
    {
        await CrearIndicesAsync(cancellationToken);

        if (await contexto.Clientes.EstimatedDocumentCountAsync(cancellationToken: cancellationToken) > 0)
        {
            logger.LogInformation("La base ya tiene clientes; no se ejecuta el seed.");
            return;
        }

        var correos = opciones.Value.Correos;
        var clientes = new[]
        {
            NuevoCliente("Comercial Andina S.A.S.", correos.ElementAtOrDefault(0) ?? "cliente1@example.com"),
            NuevoCliente("Distribuidora del Valle Ltda.", correos.ElementAtOrDefault(1) ?? "cliente2@example.com"),
            NuevoCliente("Tecnología Caribe S.A.", correos.ElementAtOrDefault(2) ?? "cliente3@example.com"),
        };

        var facturas = new[]
        {
            NuevaFactura(clientes[0], "FAC-1001", 1_250_000m, 45, EstadoFactura.PrimerRecordatorio),
            NuevaFactura(clientes[0], "FAC-1002", 480_000m, 5, EstadoFactura.Activo),
            NuevaFactura(clientes[1], "FAC-2001", 3_400_000m, 75, EstadoFactura.SegundoRecordatorio),
            NuevaFactura(clientes[1], "FAC-2002", 920_000m, 120, EstadoFactura.Desactivado),
            NuevaFactura(clientes[2], "FAC-3001", 640_000m, 40, EstadoFactura.PrimerRecordatorio),
            NuevaFactura(clientes[2], "FAC-3002", 2_100_000m, 70, EstadoFactura.SegundoRecordatorio),
        };

        await contexto.Clientes.InsertManyAsync(clientes, cancellationToken: cancellationToken);
        await contexto.Facturas.InsertManyAsync(facturas, cancellationToken: cancellationToken);

        logger.LogInformation("Seed: se crearon {Clientes} clientes y {Facturas} facturas.", clientes.Length, facturas.Length);
    }

    private async Task CrearIndicesAsync(CancellationToken cancellationToken)
    {
        await contexto.Clientes.Indexes.CreateOneAsync(
            new CreateIndexModel<ClienteDocumento>(
                Builders<ClienteDocumento>.IndexKeys.Ascending(c => c.Email),
                new CreateIndexOptions { Unique = true }),
            cancellationToken: cancellationToken);

        await contexto.Facturas.Indexes.CreateOneAsync(
            new CreateIndexModel<FacturaDocumento>(Builders<FacturaDocumento>.IndexKeys.Ascending(f => f.ClienteId)),
            cancellationToken: cancellationToken);
    }

    private static ClienteDocumento NuevoCliente(string nombre, string email) =>
        new() { Id = ObjectId.GenerateNewId(), Nombre = nombre, Email = email.Trim().ToLowerInvariant() };

    private static FacturaDocumento NuevaFactura(ClienteDocumento cliente, string numero, decimal valor, int diasAtras, string estado) =>
        new()
        {
            Id = ObjectId.GenerateNewId(),
            ClienteId = cliente.Id,
            Numero = numero,
            Valor = valor,
            FechaEmision = DateTime.UtcNow.Date.AddDays(-diasAtras),
            Estado = estado,
        };
}

public interface ISeedDatos
{
    Task EjecutarAsync(CancellationToken cancellationToken = default);
}
