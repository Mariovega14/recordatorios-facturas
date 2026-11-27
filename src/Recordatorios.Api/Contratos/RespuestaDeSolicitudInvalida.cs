using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Recordatorios.Api.Contratos;

/// <summary>
/// Reemplaza la respuesta por defecto de ASP.NET ante un cuerpo mal formado (en inglés y con otro formato)
/// por la respuesta uniforme de la API, con un mensaje en español.
/// </summary>
public static class RespuestaDeSolicitudInvalida
{
    public static IActionResult Crear(ActionContext contexto) =>
        new BadRequestObjectResult(RespuestaApi.Fallo(Mensaje(contexto.ModelState)));

    public static string Mensaje(ModelStateDictionary estado)
    {
        var claves = estado.Where(e => e.Value?.Errors.Count > 0).Select(e => e.Key).ToList();

        // "" es el cuerpo completo: llegó vacío o no es un JSON válido.
        if (claves.Contains(string.Empty))
        {
            return "La solicitud debe incluir un cuerpo en formato JSON válido.";
        }

        // "$.valor" indica el campo del JSON que no se pudo leer.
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
