using DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace API.Attributes;

// Solo cambia el formato de validacion de los endpoints de version tecnica.
public sealed class ValidarSolicitudVersionTecnicaAttribute : ActionFilterAttribute
{
    private readonly bool _exigirCuenta;

    public ValidarSolicitudVersionTecnicaAttribute(bool exigirCuenta = false)
    {
        // Ejecutar antes del filtro automatico de validacion de ApiController.
        _exigirCuenta = exigirCuenta;
        Order = exigirCuenta ? -4000 : -2001;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (_exigirCuenta && !IntentarObtenerCuenta(context.HttpContext.Request, out _))
        {
            context.Result = new UnauthorizedObjectResult(CuentaRequerida());
            return;
        }

        if (!context.ModelState.IsValid)
        {
            context.Result = new OkObjectResult(new ApiResponse
            {
                Result = "error",
                Message = "Revise los campos enviados y los valores permitidos para la evaluación técnica."
            });
        }
    }

    internal static bool IntentarObtenerCuenta(HttpRequest request, out int cuenta)
    {
        cuenta = 0;
        return request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) &&
            encabezado.Count == 1 && int.TryParse(encabezado[0], out cuenta) && cuenta > 0;
    }

    internal static ApiResponse CuentaRequerida() => new()
    {
        Result = "error",
        Message = "Se requiere X-Cuenta-Id de una cuenta válida."
    };
}
