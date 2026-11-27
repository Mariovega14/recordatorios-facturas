using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Recordatorios.Application.Abstracciones;
using Recordatorios.Domain;

namespace Recordatorios.Infrastructure.Persistencia;

/// <summary>Sección "Seed": correos de los clientes de prueba.</summary>
public sealed class SeedOptions
{
    public const string Seccion = "Seed";

    /// <summary>Va vacío porque el binder suma los valores del array en vez de reemplazarlos.</summary>
    public string[] Correos { get; set; } = [];
}

/// <summary>Crea los índices y, si la base está vacía, 3 clientes de prueba con sus facturas.</summary>
internal sealed class SeedDatos(
    MongoContexto contexto, IOptions<SeedOptions> opciones, IReloj reloj, ILogger<SeedDatos> logger) : ISeedDatos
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

        // Vencimientos relativos a hoy (en días).
        var hoy = reloj.Hoy;
        var facturas = new[]
        {
            NuevaFactura(clientes[0], "FAC-1001", 1_250_000m, hoy, venceEnDias: 1, EstadoFactura.PrimerRecordatorio),
            NuevaFactura(clientes[0], "FAC-1002", 480_000m, hoy, venceEnDias: 2, EstadoFactura.Activo),
            NuevaFactura(clientes[1], "FAC-2001", 3_400_000m, hoy, venceEnDias: 0, EstadoFactura.SegundoRecordatorio),
            NuevaFactura(clientes[1], "FAC-2002", 920_000m, hoy, venceEnDias: -20, EstadoFactura.Desactivado),
            NuevaFactura(clientes[2], "FAC-3001", 640_000m, hoy, venceEnDias: 1, EstadoFactura.PrimerRecordatorio),
            NuevaFactura(clientes[2], "FAC-3002", 2_100_000m, hoy, venceEnDias: 10, EstadoFactura.Activo),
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

        // Para la revisión diaria.
        await contexto.Facturas.Indexes.CreateOneAsync(
            new CreateIndexModel<FacturaDocumento>(Builders<FacturaDocumento>.IndexKeys
                .Ascending(f => f.Estado)
                .Ascending(f => f.FechaVencimiento)),
            cancellationToken: cancellationToken);
    }

    private static ClienteDocumento NuevoCliente(string nombre, string email) =>
        new() { Id = ObjectId.GenerateNewId(), Nombre = nombre, Email = email.Trim().ToLowerInvariant() };

    private static FacturaDocumento NuevaFactura(
        ClienteDocumento cliente, string numero, decimal valor, DateTime hoy, int venceEnDias, string estado)
    {
        var vencimiento = DateTime.SpecifyKind(hoy.Date.AddDays(venceEnDias), DateTimeKind.Utc);
        return new()
        {
            Id = ObjectId.GenerateNewId(),
            ClienteId = cliente.Id,
            Numero = numero,
            Valor = valor,
            FechaEmision = vencimiento.AddDays(-30),
            FechaVencimiento = vencimiento,
            Estado = estado,
        };
    }
}

/// <summary>Carga los datos de prueba al arrancar la API.</summary>
public interface ISeedDatos
{
    Task EjecutarAsync(CancellationToken cancellationToken = default);
}
