using API.Services;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // registro con código OTP y recuperación de contraseña
    [Route("api/[controller]")]
    [ApiController]
    public class SeguridadController : ControllerBase
    {
        private readonly ICuentaAccesoManager _cuentaAccesoManager;

        public SeguridadController(ICuentaAccesoManager cuentaAccesoManager)
        {
            _cuentaAccesoManager = cuentaAccesoManager;
        }

        // POST api/Seguridad/RegistrarCuenta
        [HttpPost("RegistrarCuenta")]
        public async Task<ApiResponse> RegistrarCuenta(RegistroCuenta datos)
        {
            var response = new ApiResponse();
            try
            {
                response.Message = await _cuentaAccesoManager.RegistrarCuentaAsync(datos);
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Seguridad/VerificarCuenta
        [HttpPost("VerificarCuenta")]
        public ApiResponse VerificarCuenta(VerificacionCodigo datos)
        {
            var response = new ApiResponse();
            try
            {
                response.Message = _cuentaAccesoManager.VerificarCuenta(datos);
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Seguridad/ReenviarCodigo
        [HttpPost("ReenviarCodigo")]
        public async Task<ApiResponse> ReenviarCodigo(SolicitudCodigo datos)
        {
            var response = new ApiResponse();
            try
            {
                response.Message = await _cuentaAccesoManager.ReenviarCodigoRegistroAsync(datos);
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Seguridad/SolicitarRecuperacion
        [HttpPost("SolicitarRecuperacion")]
        public async Task<ApiResponse> SolicitarRecuperacion(SolicitudCodigo datos)
        {
            var response = new ApiResponse();
            try
            {
                response.Message = await _cuentaAccesoManager.SolicitarRecuperacionAsync(datos);
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Seguridad/ValidarCodigoRecuperacion
        // S2.07 paso 1: el código se revisa antes de mostrar los campos de la contraseña
        [HttpPost("ValidarCodigoRecuperacion")]
        public ApiResponse ValidarCodigoRecuperacion(VerificacionCodigo datos)
        {
            var response = new ApiResponse();
            try
            {
                response.Message = _cuentaAccesoManager.ValidarCodigoRecuperacion(datos);
                response.Result = "ok";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // POST api/Seguridad/RestablecerClave
        [HttpPost("RestablecerClave")]
        public ApiResponse RestablecerClave(RestablecimientoClave datos)
        {
            var response = new ApiResponse();
            try
            {
                response.Message = _cuentaAccesoManager.RestablecerClave(datos);
                response.Result = "ok";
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
