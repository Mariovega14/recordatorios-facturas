using Microsoft.Extensions.DependencyInjection;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Domain;

namespace Recordatorios.Application;

public static class DependencyInjection
{
    /// <summary>Registra la política del dominio y los casos de uso. Cada capa registra lo suyo.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Se construye explícitamente con la tabla del enunciado. Si se deja al contenedor, elige el
        // constructor que recibe IEnumerable<TransicionDeEstado> y lo resuelve como lista vacía:
        // la política quedaría sin pasos y ninguna factura recibiría recordatorios.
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
