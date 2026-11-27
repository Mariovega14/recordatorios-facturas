using Microsoft.Extensions.DependencyInjection;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Domain;

namespace Recordatorios.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Con new explícito: si no, el contenedor usa el constructor con IEnumerable y la deja vacía.
        services.AddSingleton<IPoliticaDeTransicion>(_ => new PoliticaDeTransicion());

        services.AddScoped<RedactorDeCorreo>();
        services.AddScoped<EnviadorDeRecordatorio>();

        services.AddScoped<ProcesarRecordatorios>();
        services.AddScoped<RevisarVencimientos>();
        services.AddScoped<ObtenerResumenFacturas>();
        services.AddScoped<ListarClientes>();
        services.AddScoped<CrearCliente>();
        services.AddScoped<CrearFactura>();

        return services;
    }
}
