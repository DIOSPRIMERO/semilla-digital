using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // consulta de la bitácora (solo administrador, PBI 46 CA3)
    [Route("api/[controller]")]
    [ApiController]
    [RequireRole((int)RolEnum.Administrador)]
    public class BitacoraController : ControllerBase
    {
        private readonly IBitacoraManager _bitacoraManager;

        public BitacoraController(IBitacoraManager bitacoraManager)
        {
            _bitacoraManager = bitacoraManager;
        }

        // GET api/Bitacora?desde=2026-11-01&hasta=2026-11-30&idCuenta=&accion=
        // las fechas son días de Costa Rica; devuelve los más recientes primero, hasta 500
        [HttpGet]
        public ApiResponse ObtenerBitacora([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta,
            [FromQuery] int? idCuenta, [FromQuery] string? accion)
        {
            var response = new ApiResponse();
            try
            {
                var registros = _bitacoraManager.ObtenerBitacora(desde, hasta, idCuenta, accion);
                response.Data = registros;
                response.Result = "ok";
                response.Message = registros.Count == 0
                    ? "No hay actividad con esos filtros."
                    : registros.Count == BitacoraManager.MaximoRegistros
                        ? $"Se muestran los {BitacoraManager.MaximoRegistros} registros más recientes. Use los filtros para ver otros."
                        : $"{registros.Count} registro(s).";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }

        // GET api/Bitacora/Filtros: usuarios y acciones que aparecen en la bitácora
        [HttpGet("Filtros")]
        public ApiResponse ObtenerFiltros()
        {
            var response = new ApiResponse();
            try
            {
                response.Data = _bitacoraManager.ObtenerFiltros();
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
