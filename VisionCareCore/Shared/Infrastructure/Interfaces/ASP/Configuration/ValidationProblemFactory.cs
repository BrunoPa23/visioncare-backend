using Microsoft.AspNetCore.Mvc;

namespace VisionCareCore.Shared.Infrastructure.Interfaces.ASP.Configuration;

/// <summary>
/// Respuesta 400 cuando falla la validacion de entrada: ProblemDetails en espanol, con el primer
/// error en detail para mostrarlo o leerlo en voz alta y todos los errores por campo en errors.
/// </summary>
public static class ValidationProblemFactory
{
    public static IActionResult Crear(ActionContext context)
    {
        // Las claves con $ son errores al leer el JSON; su mensaje es tecnico y no se muestra
        var jsonInvalido = context.ModelState.Any(e => e.Key.StartsWith('$') && e.Value!.Errors.Count > 0);
        var problema = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Los datos enviados no son válidos.",
            Detail = jsonInvalido
                ? "El formato de los datos enviados no es el esperado."
                : context.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
        };
        return new BadRequestObjectResult(problema) { ContentTypes = { "application/problem+json" } };
    }
}
