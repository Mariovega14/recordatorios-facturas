namespace Recordatorios.Infrastructure.Persistencia;

/// <summary>La cadena real va en user-secrets o variables de entorno.</summary>
public sealed class MongoDbOptions
{
    public const string Seccion = "MongoDb";

    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "recordatorios_facturas";
}
