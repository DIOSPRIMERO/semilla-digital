using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConfiguracionController : ControllerBase
    {
        private readonly IDeduccionesPagoManager _deducciones;
        private readonly IConfiguracionPagoManager _configuracion;
        private readonly ILogger<ConfiguracionController> _logger;

        public ConfiguracionController(IDeduccionesPagoManager deducciones, IConfiguracionPagoManager configuracion,
            ILogger<ConfiguracionController> logger)
        {
            _deducciones = deducciones;
            _configuracion = configuracion;
            _logger = logger;
        }

        [HttpGet("pago/vigente")]
        [RequireRole((int)RolEnum.Administrador)]
        public IActionResult ObtenerPagoVigente() =>
            EjecutarConfiguracion(cuenta => _configuracion.ObtenerVigente(cuenta), "Configuración de pago vigente.");

        [HttpPut("pago/tarifa")]
        [RequireRole((int)RolEnum.Administrador)]
        [ValidarCuerpo("La tarifa y el identificador de configuración deben ser números válidos.")]
        public IActionResult GuardarTarifa([FromBody] GuardarTarifaRequest solicitud) =>
            EjecutarConfiguracion(cuenta => _configuracion.GuardarTarifa(cuenta, solicitud), "Tarifa guardada.");

        [HttpPut("pago/bonificaciones")]
        [RequireRole((int)RolEnum.Administrador)]
        [ValidarCuerpo("Los porcentajes y el identificador de configuración deben ser números válidos.")]
        public IActionResult GuardarBonificaciones([FromBody] GuardarBonificacionesRequest solicitud) =>
            EjecutarConfiguracion(cuenta => _configuracion.GuardarBonificaciones(cuenta, solicitud), "Bonificaciones guardadas.");

        [HttpGet("pago/deducciones")]
        [RequireRole((int)RolEnum.Administrador)]
        public IActionResult ObtenerDeducciones() =>
            EjecutarConfiguracion(cuenta => _deducciones.Obtener(cuenta), "Deducciones vigentes.");

        [HttpPost("pago/deducciones/validar")]
        [RequireRole((int)RolEnum.Administrador)]
        [ValidarCuerpo("Los porcentajes deben ser números válidos.")]
        public IActionResult ValidarDeducciones([FromBody] DeduccionesRequest? solicitud) =>
            EjecutarConfiguracion(cuenta =>
            {
                _deducciones.Validar(cuenta, solicitud);
                return solicitud;
            }, "Los porcentajes son válidos.");

        [HttpPut("pago/deducciones")]
        [RequireRole((int)RolEnum.Administrador)]
        [ValidarCuerpo("Los porcentajes deben ser números válidos.")]
        public IActionResult GuardarDeducciones([FromBody] GuardarDeduccionesRequest? solicitud) =>
            EjecutarConfiguracion(cuenta => _deducciones.Guardar(cuenta, solicitud), "Deducciones guardadas.");

        private IActionResult EjecutarConfiguracion(Func<int, object?> operacion, string mensaje)
        {
            if (!IntentarObtenerCuenta(Request, out var cuenta))
                return Unauthorized(CuentaRequerida());

            try
            {
                return Ok(new ApiResponse { Result = "ok", Message = mensaje, Data = operacion(cuenta) });
            }
            catch (ArgumentException ex) { return Ok(Error(ex.Message)); }
            catch (UnauthorizedAccessException ex) { return StatusCode(403, Error(ex.Message)); }
            catch (ConfiguracionPagoException ex) { return Ok(Error(ex.Message, new { codigo = ex.Codigo })); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la configuración de pagos.");
                return Ok(Error("No fue posible completar la operación de configuración."));
            }
        }

        private static ApiResponse Error(string mensaje, object? datos = null) =>
            new() { Result = "error", Message = mensaje, Data = datos };

        private static ApiResponse CuentaRequerida() => Error("Se requiere X-Cuenta-Id del administrador.");

        private static bool IntentarObtenerCuenta(HttpRequest request, out int cuenta)
        {
            cuenta = 0;
            return request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) &&
                encabezado.Count == 1 && int.TryParse(encabezado[0], out cuenta) && cuenta > 0;
        }

        [AttributeUsage(AttributeTargets.Method)]
        private sealed class ValidarCuerpoAttribute : ActionFilterAttribute
        {
            private readonly string _mensaje;

            public ValidarCuerpoAttribute(string mensaje)
            {
                _mensaje = mensaje;
                Order = -4000;
            }

            public override void OnActionExecuting(ActionExecutingContext context)
            {
                if (!IntentarObtenerCuenta(context.HttpContext.Request, out _))
                    context.Result = new UnauthorizedObjectResult(CuentaRequerida());
                else if (!context.ModelState.IsValid || !context.ActionArguments.Values.Any(valor => valor is not null))
                    context.Result = new OkObjectResult(Error(_mensaje));
            }
        }

    }
}
