using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // reporte financiero por ubicación (solo administrador, PBI 45 CA3)
    [Route("api/[controller]")]
    [ApiController]
    [RequireRole((int)RolEnum.Administrador)]
    public class ReporteFinancieroController : ControllerBase
    {
        private readonly IReporteFinancieroManager _reporteManager;

        public ReporteFinancieroController(IReporteFinancieroManager reporteManager)
        {
            _reporteManager = reporteManager;
        }

        // GET api/ReporteFinanciero?anio=2027&mes=1&provincia=&canton=&distrito=
        // una fila por distrito; los totales de cantón y provincia son la suma de esas filas (CA2)
        [HttpGet]
        public ApiResponse ObtenerReporte([FromQuery] int anio, [FromQuery] int mes,
            [FromQuery] string? provincia, [FromQuery] string? canton, [FromQuery] string? distrito)
        {
            var response = new ApiResponse();
            try
            {
                var montos = _reporteManager.ObtenerReporte(anio, mes, provincia, canton, distrito);
                response.Data = montos;
                response.Result = "ok";
                response.Message = montos.Count == 0
                    ? "No hay pagos en este período."
                    : $"{montos.Count} distrito(s) con pagos.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/ReporteFinanciero/Periodos: meses que tienen pagos registrados
        [HttpGet("Periodos")]
        public ApiResponse ObtenerPeriodos()
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _reporteManager.ObtenerPeriodos();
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
