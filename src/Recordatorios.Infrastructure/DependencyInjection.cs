using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Recordatorios.Application.Abstracciones;
using Recordatorios.Infrastructure.Calendario;
using Recordatorios.Infrastructure.Email;
using Recordatorios.Infrastructure.Persistencia;

namespace Recordatorios.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra las implementaciones reales de las interfaces que define Application.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MongoDbOptions>(configuration.GetSection(MongoDbOptions.Seccion));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.Seccion));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.Seccion));
        services.Configure<CalendarioOptions>(configuration.GetSection(CalendarioOptions.Seccion));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IReloj, RelojDelNegocio>();
        services.AddSingleton<MongoContexto>();
        services.AddScoped<IClienteRepository, MongoClienteRepository>();
        services.AddScoped<IFacturaRepository, MongoFacturaRepository>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<ISeedDatos, SeedDatos>();

        return services;
    }
}
