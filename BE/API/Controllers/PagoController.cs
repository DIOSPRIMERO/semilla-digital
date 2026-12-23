using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PagoController : ControllerBase
    {
        private readonly IPlanPagoManager _planes;
        private readonly ILogger<PagoController> _logger;
        private readonly IPagoMensualManager _mensualidades;

        public PagoController(IPlanPagoManager planes, ILogger<PagoController> logger, IPagoMensualManager mensualidades)
        {
            _planes = planes;
            _logger = logger;
            _mensualidades = mensualidades;
        }

        [HttpGet("historial/{idPropiedad:int}")]
        [RequireRole((int)RolEnum.Administrador, (int)RolEnum.Dueno)]
        [ValidarSolicitudVersionTecnica(exigirCuenta: true)]
        public IActionResult Historial(int idPropiedad, [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta)
            => Ejecutar(cuenta => _planes.Historial(cuenta, idPropiedad, desde, hasta));

        private IActionResult Ejecutar(Func<int, object> operacion)
        {
            if (!ValidarSolicitudVersionTecnicaAttribute.IntentarObtenerCuenta(Request, out var cuenta))
                return Unauthorized(ValidarSolicitudVersionTecnicaAttribute.CuentaRequerida());
            try
            {
                var respuesta = new ApiResponse { Result = "ok", Data = operacion(cuenta) };
                if (respuesta.Data is GeneracionMensual mensualidad && mensualidad.Fallos.Count > 0)
                {
                    respuesta.Result = "error";
                    respuesta.Message = "Se conservaron los pagos registrados. Revise los planes que no pudieron procesarse.";
                }
                return Ok(respuesta);
            }
            catch (ArgumentException ex)
            {
                return Ok(new ApiResponse { Result = "error", Message = MensajeError.Para(ex) });
            }
            catch (SqlException ex) when (ex.Number is >= 53800 and <= 53813)
            {
                var respuesta = new ApiResponse { Result = "error", Message = MensajeError.Para(ex), Data = new { codigo = ex.Number } };
                return ex.Number == 53806 ? StatusCode(403, respuesta) : Ok(respuesta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la operación de plan de pago.");
                return Ok(new ApiResponse { Result = "error", Message = "No fue posible completar la operación del plan." });
            }
        }

        [HttpPost("generacion-planes")]
        [RequireRole((int)RolEnum.Administrador)]
        [ValidarSolicitudVersionTecnica(exigirCuenta: true)]
        public IActionResult GenerarPlanes([FromBody] ActivarPlanPagoRequest plan)
            => Ejecutar(cuenta => _planes.Activar(cuenta, plan));

        [HttpPost("generacion-mensual")]
        [RequireRole((int)RolEnum.Administrador)]
        [ValidarSolicitudVersionTecnica(exigirCuenta: true)]
        public IActionResult GenerarMensualidad() => Ejecutar(cuenta => _mensualidades.Generar(cuenta,
            HttpContext.RequestAborted));

    }
}
