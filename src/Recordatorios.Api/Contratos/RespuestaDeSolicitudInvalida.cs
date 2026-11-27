using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Recordatorios.Api.Contratos;

// Cambia el 400 por defecto de ASP.NET (en inglés) por nuestra respuesta en español.
public static class RespuestaDeSolicitudInvalida
{
    public static IActionResult Crear(ActionContext contexto) =>
        new BadRequestObjectResult(RespuestaApi.Fallo(Mensaje(contexto.ModelState)));

    public static string Mensaje(ModelStateDictionary estado)
    {
        var claves = estado.Where(e => e.Value?.Errors.Count > 0).Select(e => e.Key).ToList();

        // "" = cuerpo vacío o JSON inválido.
        if (claves.Contains(string.Empty))
        {
            return "La solicitud debe incluir un cuerpo en formato JSON válido.";
        }

        // Ej: "$.valor"
        var campos = claves
            .Where(c => c.StartsWith("$.", StringComparison.Ordinal))
            .Select(c => c[2..])
            .Distinct()
            .ToList();

        return campos.Count switch
        {
            0 => "La solicitud no es válida.",
            1 => $"El campo \"{campos[0]}\" tiene un formato inválido.",
            _ => $"Los campos {string.Join(", ", campos.Select(c => $"\"{c}\""))} tienen un formato inválido.",
        };
    }
}
