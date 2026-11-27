using Recordatorios.Api.Middleware;
using Recordatorios.Application.CasosDeUso;
using Recordatorios.Infrastructure;
using Recordatorios.Infrastructure.Persistencia;

const string PoliticaCors = "Frontend";

var builder = WebApplication.CreateBuilder(args);

// Implementaciones reales de las interfaces de Application (MongoDB, SMTP, seed).
builder.Services.AddInfrastructure(builder.Configuration);

// Casos de uso.
builder.Services.AddScoped<EnviadorDeRecordatorio>();
builder.Services.AddScoped<ProcesarRecordatorios>();
builder.Services.AddScoped<RevisarVencimientos>();
builder.Services.AddScoped<ObtenerResumenFacturas>();
builder.Services.AddScoped<ListarClientes>();
builder.Services.AddScoped<CrearCliente>();
builder.Services.AddScoped<CrearFactura>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    opciones.IncludeXmlComments(xml);
});

// Los orígenes permitidos se configuran sin recompilar, por ejemplo el dominio de Vercel.
var origenes = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(opciones => opciones.AddPolicy(PoliticaCors, politica =>
    politica.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<ISeedDatos>().EjecutarAsync();
}

app.UseMiddleware<ManejoDeErroresMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(PoliticaCors);
app.MapControllers();

app.Run();
