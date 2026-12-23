using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // tasks 85 y 89: comparación entre la declaración del dueño y la evaluación del ingeniero
    [Route("api/[controller]")]
    [ApiController]
    public class ComparacionController : ControllerBase
    {
        // GET api/Comparacion/5
        // el dueño solo ve sus fincas, el ingeniero sus visitas y el administrador todas
        [HttpGet("{idAsignacion:int}")]
        [RequireRole((int)RolEnum.Dueno, (int)RolEnum.Ingeniero, (int)RolEnum.Administrador)]
        public ApiResponse ObtenerComparacion(int idAsignacion)
        {
            var response = new ApiResponse();
            try
            {
                int idRol = int.Parse(Request.Headers["X-Rol-Id"].FirstOrDefault()!);
                if (!int.TryParse(Request.Headers["X-Cuenta-Id"].FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                    throw new Exception("Se requiere la cuenta que consulta (encabezado X-Cuenta-Id).");

                var manager = new ComparacionManager();
                var comparacion = manager.ObtenerComparacion(idAsignacion, idCuenta, idRol);

                response.Data = comparacion;
                response.Result = "ok";
                if (!comparacion.TieneEvaluacion)
                    response.Message = "La visita todavía no tiene evaluación, solo se muestra lo declarado.";
                else if (comparacion.CantidadDiferencias == 0)
                    response.Message = "La evaluación coincide con lo declarado.";
                else
                    response.Message = $"{comparacion.CantidadDiferencias} diferencia(s) con lo declarado.";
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
