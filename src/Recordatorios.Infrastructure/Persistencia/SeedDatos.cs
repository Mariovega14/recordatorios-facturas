using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Recordatorios.Application.Abstracciones;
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
/// Los vencimientos son relativos a hoy, para que la primera revisión automática ya tenga avisos que enviar.
/// </summary>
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

        // Días para vencer, contados desde hoy. Con la política (1 día antes y día del vencimiento),
        // la primera revisión avanza FAC-1001, FAC-2001 y FAC-3001. Las activas y desactivadas no se tocan.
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

        // La revisión diaria busca por estado y fecha de vencimiento.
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

public interface ISeedDatos
{
    Task EjecutarAsync(CancellationToken cancellationToken = default);
}
