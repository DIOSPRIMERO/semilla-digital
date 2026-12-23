using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // gestión de usuarios (solo administrador); el rol se cambia con POST api/Rol/Asignar
    // el id del administrador llega en el encabezado X-Cuenta-Id, nunca en el cuerpo
    [Route("api/[controller]")]
    [ApiController]
    [RequireRole((int)RolEnum.Administrador)]
    public class GestionUsuarioController : ControllerBase
    {
        private readonly IUsuarioGestionManager _usuarioGestionManager;

        public GestionUsuarioController(IUsuarioGestionManager usuarioGestionManager)
        {
            _usuarioGestionManager = usuarioGestionManager;
        }

        // GET api/GestionUsuario?idRol=&estado=&busqueda=
        [HttpGet]
        public ApiResponse ObtenerUsuarios([FromQuery] int? idRol, [FromQuery] string? estado, [FromQuery] string? busqueda)
        {
            var response = new ApiResponse();
            try
            {
                var usuarios = _usuarioGestionManager.ObtenerUsuarios(idRol, estado, busqueda);
                response.Data = usuarios;
                response.Result = "ok";
                response.Message = usuarios.Count == 0
                    ? "No hay usuarios con esos filtros."
                    : $"{usuarios.Count} usuario(s).";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/GestionUsuario
        [HttpPost]
        public ApiResponse CrearUsuario([FromBody] SolicitudCreacionUsuario solicitud)
        {
            var response = new ApiResponse();
            try
            {
                solicitud.IdCuentaAdministrador = ObtenerIdCuenta();
                var resultado = _usuarioGestionManager.CrearUsuario(solicitud);
                response.Data = resultado;
                response.Result = "ok";
                response.Message = "El usuario se creó y ya puede iniciar sesión.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // PUT api/GestionUsuario/{id}
        [HttpPut("{id:int}")]
        public ApiResponse ModificarUsuario(int id, [FromBody] SolicitudModificacionUsuario solicitud)
        {
            var response = new ApiResponse();
            try
            {
                solicitud.IdCuenta = id;
                solicitud.IdCuentaAdministrador = ObtenerIdCuenta();
                response.Data = _usuarioGestionManager.ModificarUsuario(solicitud);
                response.Result = "ok";
                response.Message = "Los datos del usuario se actualizaron.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/GestionUsuario/{id}/Desactivar
        [HttpPost("{id:int}/Desactivar")]
        public ApiResponse Desactivar(int id)
            => CambiarEstado(id, AccionEstadoUsuario.Desactivar, "El usuario se desactivó. Su historial se conserva.");

        // POST api/GestionUsuario/{id}/Activar
        [HttpPost("{id:int}/Activar")]
        public ApiResponse Activar(int id)
            => CambiarEstado(id, AccionEstadoUsuario.Activar, "El usuario se activó y ya puede iniciar sesión.");

        // POST api/GestionUsuario/{id}/Aprobar
        [HttpPost("{id:int}/Aprobar")]
        public ApiResponse Aprobar(int id)
            => CambiarEstado(id, AccionEstadoUsuario.Aprobar, "La cuenta del ingeniero se aprobó.");

        // POST api/GestionUsuario/{id}/Rechazar
        [HttpPost("{id:int}/Rechazar")]
        public ApiResponse Rechazar(int id)
            => CambiarEstado(id, AccionEstadoUsuario.Rechazar, "La cuenta del ingeniero se rechazó.");

        private ApiResponse CambiarEstado(int id, string accion, string mensaje)
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _usuarioGestionManager.CambiarEstado(id, accion, ObtenerIdCuenta());
                response.Result = "ok";
                response.Message = mensaje;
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
