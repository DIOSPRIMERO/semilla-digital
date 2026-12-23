using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // task 131: reportes con filtro por período
    [Route("api/[controller]")]
    [ApiController]
    public class ReporteController : ControllerBase
    {
        // GET api/Reporte/Ingeniero?periodo=mensual&mes=10&anio=2026
        [HttpGet("Ingeniero")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public ApiResponse ObtenerReporteIngeniero(string? periodo, int? mes, int anio)
        {
            var response = new ApiResponse();
            try
            {
                if (!int.TryParse(Request.Headers["X-Cuenta-Id"].FirstOrDefault(), out int idCuenta) || idCuenta <= 0)
                    throw new Exception("Se requiere la cuenta del ingeniero (encabezado X-Cuenta-Id).");

                var manager = new ReporteManager();
                var fincas = manager.ObtenerReporteIngeniero(idCuenta, periodo, mes, anio);

                response.Data = fincas;
                response.Result = "ok";
                response.Message = fincas.Count == 0
                    ? "No hay evaluaciones en este período."
                    : $"{fincas.Count} finca(s) evaluada(s) en el período.";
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
