using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // task 90: fotografías de la evaluación técnica
    [Route("api/[controller]")]
    [ApiController]
    public class EvidenciaController : ControllerBase
    {
        // POST api/Evidencia/RegistrarEvidencias
        [HttpPost("RegistrarEvidencias")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public ApiResponse RegistrarEvidencias([FromBody] RegistroEvidencias datos)
        {
            var response = new ApiResponse();
            try
            {
                if (!Request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado) ||
                    !int.TryParse(encabezado.FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                    throw new Exception("Se requiere la cuenta del ingeniero (encabezado X-Cuenta-Id).");

                datos.IdCuentaIngeniero = idCuenta;
                var manager = new EvidenciaManager();
                var evidencias = manager.RegistrarEvidencias(datos);

                response.Data = evidencias;
                response.Result = "ok";
                response.Message = "Las fotografías quedaron guardadas en la evaluación.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/Evidencia/ObtenerEvidencias/5
        [HttpGet("ObtenerEvidencias/{idVersionTecnica}")]
        [RequireRole((int)RolEnum.Administrador, (int)RolEnum.Ingeniero, (int)RolEnum.Dueno)]
        public ApiResponse ObtenerEvidencias(int idVersionTecnica)
        {
            var response = new ApiResponse();
            try
            {
                // el administrador ve todas, el ingeniero las de sus visitas y el propietario las de sus fincas
                int idRol = int.Parse(Request.Headers["X-Rol-Id"].FirstOrDefault()!);
                if (!int.TryParse(Request.Headers["X-Cuenta-Id"].FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                    throw new Exception("Se requiere la cuenta (encabezado X-Cuenta-Id).");

                var manager = new EvidenciaManager();
                response.Data = manager.ObtenerEvidencias(idVersionTecnica, idCuenta, idRol);
                response.Result = "ok";
                response.Message = "Fotografías de la evaluación.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }
    }
}
