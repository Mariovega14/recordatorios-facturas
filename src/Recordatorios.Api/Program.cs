using Recordatorios.Api.Contratos;
using Recordatorios.Api.Middleware;
using Recordatorios.Application;
using Recordatorios.Infrastructure;
using Recordatorios.Infrastructure.Persistencia;

const string PoliticaCors = "Frontend";

var builder = WebApplication.CreateBuilder(args);

// Raíz de composición: cada capa registra sus propias dependencias.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddControllers()
    // Un cuerpo mal formado también responde con la forma uniforme y en español.
    .ConfigureApiBehaviorOptions(opciones => opciones.InvalidModelStateResponseFactory = RespuestaDeSolicitudInvalida.Crear);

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
