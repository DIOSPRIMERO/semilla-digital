using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // gestión de roles (solo administrador)
    // el id del administrador llega en el encabezado X-Cuenta-Id, nunca en el cuerpo
    [Route("api/[controller]")]
    [ApiController]
    [RequireRole((int)RolEnum.Administrador)]
    public class RolController : ControllerBase
    {
        private readonly IRolManager _rolManager;

        public RolController(IRolManager rolManager)
        {
            _rolManager = rolManager;
        }

        // GET api/Rol
        [HttpGet]
        public ApiResponse ObtenerRoles()
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _rolManager.ObtenerRoles();
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/Rol/Permisos: qué puede hacer cada rol
        [HttpGet("Permisos")]
        public ApiResponse ObtenerPermisos()
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _rolManager.ObtenerMatrizPermisos();
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Rol/Asignar
        [HttpPost("Asignar")]
        public ApiResponse AsignarRol([FromBody] SolicitudAsignacionRol solicitud)
        {
            var response = new ApiResponse();
            try
            {
                solicitud.IdCuentaAdministrador = ObtenerIdCuenta();
                var resultado = _rolManager.AsignarRol(solicitud);
                response.Data = resultado;
                response.Result = "ok";
                response.Message = $"La cuenta ahora tiene el rol {RolManager.Etiqueta(resultado.Rol)}.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // DELETE api/Rol/{id}
        // los roles son fijos: siempre responde con el motivo por el que no se elimina
        [HttpDelete("{id:int}")]
        public ApiResponse EliminarRol(int id)
        {
            var response = new ApiResponse();
            try
            {
                _rolManager.EliminarRol(id, ObtenerIdCuenta());
                response.Result = "ok";
                response.Message = "El rol se eliminó.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        private int ObtenerIdCuenta()
        {
            if (!Request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) ||
                !int.TryParse(encabezado.FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                throw new Exception("Se requiere la cuenta del administrador (encabezado X-Cuenta-Id).");
            return idCuenta;
        }
    }
}
