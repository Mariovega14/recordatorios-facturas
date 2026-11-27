using Microsoft.Extensions.DependencyInjection;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Domain;

namespace Recordatorios.Application;

public static class DependencyInjection
{
    /// <summary>Registra la política del dominio y los casos de uso. Cada capa registra lo suyo.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IPoliticaDeTransicion, PoliticaDeTransicion>();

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
