using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ColaController : ControllerBase
    {
        private readonly IAsignacionManager _asignacionManager;
        private readonly ILogger<ColaController> _logger;

        public ColaController(
            IAsignacionManager asignacionManager,
            ILogger<ColaController> logger)
        {
            _asignacionManager = asignacionManager;
            _logger = logger;
        }

        // GET api/Cola?provincia=&canton=&distrito=
        [HttpGet]
        [RequireRole(
            (int)RolEnum.Ingeniero,
            (int)RolEnum.Administrador)]
        public ApiResponse ObtenerCola(
            [FromQuery] string? provincia,
            [FromQuery] string? canton,
            [FromQuery] string? distrito)
        {
            var response = new ApiResponse();

            try
            {
                var cola = _asignacionManager.ObtenerCola(
                    provincia,
                    canton,
                    distrito);

                response.Data = cola;
                response.Result = "ok";
                response.Message = cola.Count == 0
                    ? "No hay fincas pendientes de evaluación."
                    : $"{cola.Count} finca(s) pendiente(s) de evaluación.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }

            return response;
        }

        // POST api/Cola/{idPropiedad}/Tomar
        [HttpPost("{idPropiedad:int}/Tomar")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public IActionResult TomarPropiedad(int idPropiedad)
        {
            // la cuenta la pone IdentidadTokenMiddleware con los datos del token; la BD valida su rol y estado
            if (!Request.Headers.TryGetValue("X-Cuenta-Id", out var header) ||
                !int.TryParse(header.FirstOrDefault(), out var cuenta) ||
                cuenta <= 0)
            {
                return Unauthorized(new ApiResponse
                {
                    Result = "error",
                    Message = "Se requiere X-Cuenta-Id del ingeniero."
                });
            }

            try
            {
                var resultado = _asignacionManager.TomarPropiedad(
                    idPropiedad,
                    cuenta);

                return Ok(new ApiResponse
                {
                    Result = "ok",
                    Message = "La finca quedó asignada a su cuenta y salió de la cola.",
                    Data = new
                    {
                        idAsignacion = resultado.Id,
                        idPropiedad = resultado.IdPropiedad,
                        estado = resultado.Estado,
                        estadoPropiedad = resultado.EstadoPropiedad
                    }
                });
            }
            catch (ArgumentException ex)
            {
                return Ok(new ApiResponse
                {
                    Result = "error",
                    Message = ex.Message
                });
            }
            catch (ColaAsignacionException ex)
            {
                var response = new ApiResponse
                {
                    Result = "error",
                    Message = MensajeError.Para(ex),
                    Data = new
                    {
                        codigo = ex.Codigo
                    }
                };

                if (ex.Codigo is 51701 or 51702 or 51708)
                {
                    return StatusCode(403, response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error al tomar una propiedad de la cola.");

                return Ok(new ApiResponse
                {
                    Result = "error",
                    Message = "No fue posible tomar la finca. Intente nuevamente."
                });
            }
        }
    }
}