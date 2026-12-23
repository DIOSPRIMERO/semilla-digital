using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // registro y reenvío de fincas (declaración del propietario)
    [Route("api/[controller]")]
    [ApiController]
    public class FincaController : ControllerBase
    {
        private readonly IDeclaracionManager _declaracionManager;
        private readonly ILogger<FincaController> _logger;

        public FincaController(IDeclaracionManager declaracionManager, ILogger<FincaController> logger)
        {
            _declaracionManager = declaracionManager;
            _logger = logger;
        }

        [HttpGet("{idPropiedad:int}/declaraciones")]
        [RequireRole((int)RolEnum.Dueno)]
        public ApiResponse ObtenerDeclaraciones(int idPropiedad)
        {
            if (!TryObtenerCuenta(out var idCuenta))
                return new ApiResponse { Result = "error", Message = "Se requiere la cuenta del propietario (encabezado X-Cuenta-Id)." };

            try
            {
                return new ApiResponse
                {
                    Result = "ok",
                    Data = _declaracionManager.ObtenerDeclaraciones(idCuenta, idPropiedad),
                    Message = "Declaraciones recuperadas."
                };
            }
            catch (ArgumentException ex)
            {
                return new ApiResponse { Result = "error", Message = MensajeError.Para(ex) };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar las declaraciones de la finca {IdPropiedad}.", idPropiedad);
                return new ApiResponse { Result = "error", Message = "No fue posible consultar las declaraciones." };
            }
        }

        // GET api/Finca/Mias: las fincas del propietario con su estado vigente
        [HttpGet("Mias")]
        [RequireRole((int)RolEnum.Dueno)]
        public ApiResponse ListarMisFincas()
        {
            if (!TryObtenerCuenta(out var idCuenta))
                return new ApiResponse { Result = "error", Message = "Se requiere la cuenta del propietario (encabezado X-Cuenta-Id)." };

            try
            {
                return new ApiResponse
                {
                    Result = "ok",
                    Data = _declaracionManager.ListarPropiedadesDueno(idCuenta),
                    Message = "Fincas recuperadas."
                };
            }
            catch (ArgumentException ex)
            {
                return new ApiResponse { Result = "error", Message = MensajeError.Para(ex) };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar las fincas de la cuenta {IdCuenta}.", idCuenta);
                return new ApiResponse { Result = "error", Message = "No fue posible consultar las fincas." };
            }
        }

        // GET api/Finca/{idPropiedad}/evaluacion: resultado de la última evaluación resuelta (Data nula si aún no hay)
        [HttpGet("{idPropiedad:int}/evaluacion")]
        [RequireRole((int)RolEnum.Dueno)]
        public ApiResponse ObtenerResultadoEvaluacion(int idPropiedad)
        {
            if (!TryObtenerCuenta(out var idCuenta))
                return new ApiResponse { Result = "error", Message = "Se requiere la cuenta del propietario (encabezado X-Cuenta-Id)." };

            try
            {
                var resultado = _declaracionManager.ObtenerResultadoEvaluacion(idCuenta, idPropiedad);
                return new ApiResponse
                {
                    Result = "ok",
                    Data = resultado,
                    Message = resultado is null ? "La finca aún no tiene una evaluación resuelta." : "Resultado recuperado."
                };
            }
            catch (ArgumentException ex)
            {
                return new ApiResponse { Result = "error", Message = MensajeError.Para(ex) };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar el resultado de la finca {IdPropiedad}.", idPropiedad);
                return new ApiResponse { Result = "error", Message = "No fue posible consultar el resultado de la evaluación." };
            }
        }

        private bool TryObtenerCuenta(out int idCuenta)
        {
            idCuenta = 0;
            return Request.Headers.TryGetValue("X-Cuenta-Id", out var encabezado)
                && encabezado.Count == 1
                && int.TryParse(encabezado[0], out idCuenta)
                && idCuenta > 0;
        }

        // POST api/Finca/EnviarDeclaracion
        // el id del propietario llega en el encabezado X-Cuenta-Id, nunca en el cuerpo
        [HttpPost("EnviarDeclaracion")]
        [RequireRole((int)RolEnum.Dueno)]
        public ApiResponse EnviarDeclaracion([FromBody] DeclaracionPropiedad datos)
        {
            var response = new ApiResponse();
            try
            {
                if (!TryObtenerCuenta(out var idCuenta))
                    throw new Exception("Se requiere la cuenta del propietario (encabezado X-Cuenta-Id).");

                datos.IdCuentaDueno = idCuenta;

                var resultado = _declaracionManager.EnviarDeclaracion(datos);
                response.Data = new
                {
                    idPropiedad = resultado.IdPropiedad,
                    nombre = resultado.Nombre,
                    idDeclaracion = resultado.Id,
                    numeroEnvio = resultado.NumeroEnvio,
                    estado = resultado.Estado,
                    fotosRegistradas = resultado.FotosRegistradas
                };
                response.Result = "ok";
                response.Message = resultado.NumeroEnvio == 1
                    ? "La finca quedó registrada y pendiente de evaluación."
                    : "La finca se reenvió y quedó pendiente de evaluación.";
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
