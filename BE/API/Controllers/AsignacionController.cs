using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // asignaciones de visitas: asignar, responder y reasignar
    // el id de la cuenta llega en el encabezado X-Cuenta-Id, nunca en el cuerpo
    [Route("api/[controller]")]
    [ApiController]
    public class AsignacionController : ControllerBase
    {
        private readonly IAsignacionManager _asignacionManager;

        public AsignacionController(IAsignacionManager asignacionManager)
        {
            _asignacionManager = asignacionManager;
        }

        // POST api/Asignacion
        [HttpPost]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse AsignarPropiedad([FromBody] SolicitudAsignacion solicitud)
        {
            var response = new ApiResponse();
            try
            {
                solicitud.IdCuentaAdministrador = ObtenerIdCuenta("del administrador");
                var resultado = _asignacionManager.AsignarPropiedad(solicitud);
                response.Data = new
                {
                    idAsignacion = resultado.Id,
                    idPropiedad = resultado.IdPropiedad,
                    estado = resultado.Estado,
                    estadoPropiedad = resultado.EstadoPropiedad
                };
                response.Result = "ok";
                response.Message = "La finca se asignó y queda pendiente de que el ingeniero la acepte.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/Asignacion/Mias?soloActivas=true  (Mis visitas)
        [HttpGet("Mias")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public ApiResponse ObtenerMisAsignaciones([FromQuery] bool soloActivas = true)
        {
            var response = new ApiResponse();
            try
            {
                var idCuenta = ObtenerIdCuenta("del ingeniero");
                var asignaciones = _asignacionManager.ObtenerAsignacionesIngeniero(idCuenta, soloActivas);
                response.Data = asignaciones;
                response.Result = "ok";
                response.Message = asignaciones.Count == 0
                    ? "No tiene visitas asignadas."
                    : $"{asignaciones.Count} visita(s) asignada(s).";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Asignacion/{id}/Responder
        [HttpPost("{id:int}/Responder")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public ApiResponse ResponderAsignacion(int id, [FromBody] RespuestaAsignacion respuesta)
        {
            var response = new ApiResponse();
            try
            {
                respuesta.IdAsignacion = id;
                respuesta.IdCuentaIngeniero = ObtenerIdCuenta("del ingeniero");
                var resultado = _asignacionManager.ResponderAsignacion(respuesta);
                response.Data = new
                {
                    idAsignacion = resultado.Id,
                    estado = resultado.Estado,
                    estadoPropiedad = resultado.EstadoPropiedad
                };
                response.Result = "ok";
                response.Message = respuesta.Acepta
                    ? "Aceptó la asignación. La visita aparece en Mis visitas."
                    : "Declinó la asignación. La finca volvió a la cola de evaluación.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Asignacion/{id}/Reasignar
        [HttpPost("{id:int}/Reasignar")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse ReasignarPropiedad(int id, [FromBody] SolicitudReasignacion solicitud)
        {
            var response = new ApiResponse();
            try
            {
                solicitud.IdAsignacion = id;
                solicitud.IdCuentaAdministrador = ObtenerIdCuenta("del administrador");
                var resultado = _asignacionManager.ReasignarPropiedad(solicitud);
                response.Data = new
                {
                    idAsignacion = resultado.Id,
                    idAsignacionCancelada = resultado.IdAsignacionCancelada,
                    idPropiedad = resultado.IdPropiedad,
                    estado = resultado.Estado,
                    estadoPropiedad = resultado.EstadoPropiedad
                };
                response.Result = "ok";
                response.Message = "La finca se reasignó y queda pendiente de que el nuevo ingeniero la acepte.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/Asignacion/Activas  (pestañas Asignadas y En evaluación del administrador)
        [HttpGet("Activas")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse ObtenerAsignacionesActivas()
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _asignacionManager.ObtenerAsignacionesActivas();
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/Asignacion/Ingenieros  (lista para asignar y reasignar)
        [HttpGet("Ingenieros")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse ObtenerIngenierosActivos()
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _asignacionManager.ObtenerIngenierosActivos();
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        private int ObtenerIdCuenta(string descripcion)
        {
            if (!Request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) ||
                !int.TryParse(encabezado.FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                throw new Exception($"Se requiere la cuenta {descripcion} (encabezado X-Cuenta-Id).");
            return idCuenta;
        }
    }
}
