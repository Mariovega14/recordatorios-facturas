using Recordatorios.Api.Contratos;
using Recordatorios.Api.Middleware;
using Recordatorios.Application;
using Recordatorios.Infrastructure;
using Recordatorios.Infrastructure.Persistencia;

const string PoliticaCors = "Frontend";

var builder = WebApplication.CreateBuilder(args);

// Cada capa registra sus dependencias.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddControllers()
    // Errores de formato en español.
    .ConfigureApiBehaviorOptions(opciones => opciones.InvalidModelStateResponseFactory = RespuestaDeSolicitudInvalida.Crear);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    opciones.IncludeXmlComments(xml);
});

// Orígenes permitidos en appsettings (ej. el dominio de Vercel).
var origenes = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(opciones => opciones.AddPolicy(PoliticaCors, politica =>
    politica.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Datos de prueba si la base está vacía.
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
