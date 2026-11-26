namespace Recordatorios.Infrastructure.Persistencia;

public sealed class MongoDbOptions
{
    public const string Seccion = "MongoDb";

    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "recordatorios_facturas";
}
