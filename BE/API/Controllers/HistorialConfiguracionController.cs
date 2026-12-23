using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/Configuracion/pago/historial")]
    [ApiController]
    [RequireRole((int)RolEnum.Administrador)]
    public class HistorialConfiguracionController : ControladorBase
    {
        private readonly IHistorialConfiguracionManager _historialManager;

        public HistorialConfiguracionController(IHistorialConfiguracionManager historialManager)
        {
            _historialManager = historialManager;
        }

        // GET api/Configuracion/pago/historial
        [HttpGet]
        public ApiResponse Obtener() => Ejecutar(() => _historialManager.Obtener(ObtenerIdCuenta()));
    }
}
