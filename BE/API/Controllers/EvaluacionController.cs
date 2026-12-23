using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // formulario de evaluación técnica de una visita
    // la decisión (aprobar o rechazar) sigue en POST api/Visita/RegistrarResolucion
    // el id de la cuenta llega en el encabezado X-Cuenta-Id, nunca en el cuerpo
    [Route("api/[controller]")]
    [ApiController]
    public class EvaluacionController : ControllerBase
    {
        private readonly IEvaluacionFormularioManager _evaluacionFormularioManager;
        private readonly ILogger<EvaluacionController> _logger;

        public EvaluacionController(IEvaluacionFormularioManager evaluacionFormularioManager, ILogger<EvaluacionController> logger)
        {
            _evaluacionFormularioManager = evaluacionFormularioManager;
            _logger = logger;
        }

        // GET api/Evaluacion/{idAsignacion}: lo declarado y el borrador técnico, si existe
        [HttpGet("{idAsignacion:int}")]
        [RequireRole((int)RolEnum.Ingeniero, (int)RolEnum.Administrador)]
        public ApiResponse Obtener(int idAsignacion)
        {
            return Ejecutar(cuenta => _evaluacionFormularioManager.Obtener(idAsignacion, cuenta), null);
        }

        // POST api/Evaluacion/{idAsignacion}: guarda el formulario; el primer guardado inicia la evaluación
        [HttpPost("{idAsignacion:int}")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public ApiResponse Guardar(int idAsignacion, [FromBody] SolicitudEvaluacionFormulario solicitud)
        {
            return Ejecutar(cuenta => _evaluacionFormularioManager.Guardar(idAsignacion, cuenta, solicitud),
                "La evaluación se guardó. La declaración del propietario no se modificó.");
        }

        private ApiResponse Ejecutar(Func<int, object> operacion, string? mensaje)
        {
            var response = new ApiResponse();
            try
            {
                response.Data = operacion(ObtenerIdCuenta());
                response.Result = "ok";
                response.Message = mensaje ?? string.Empty;
            }
            catch (VersionTecnicaException ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            catch (ArgumentException ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            catch (System.ComponentModel.DataAnnotations.ValidationException ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en el formulario de evaluación técnica.");
                response.Result = "error";
                response.Message = "No fue posible completar la operación de evaluación. Intente nuevamente.";
            }
            return response;
        }

        private int ObtenerIdCuenta()
        {
            if (!Request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) ||
                !int.TryParse(encabezado.FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                throw new ArgumentException("Se requiere la cuenta (encabezado X-Cuenta-Id).");
            return idCuenta;
        }
    }
}
