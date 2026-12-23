using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // totales del panel de inicio de cada rol
    [Route("api/[controller]")]
    [ApiController]
    public class PanelController : ControladorBase
    {
        private readonly IPanelManager _panelManager;

        public PanelController(IPanelManager panelManager)
        {
            _panelManager = panelManager;
        }

        [HttpGet("Administrador")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse Administrador() => Ejecutar(() => _panelManager.ObtenerAdministrador(ObtenerIdCuenta()));

        [HttpGet("Ingeniero")]
        [RequireRole((int)RolEnum.Ingeniero)]
        public ApiResponse Ingeniero() => Ejecutar(() => _panelManager.ObtenerIngeniero(ObtenerIdCuenta()));

        [HttpGet("Dueno")]
        [RequireRole((int)RolEnum.Dueno)]
        public ApiResponse Dueno() => Ejecutar(() => _panelManager.ObtenerDueno(ObtenerIdCuenta()));
    }
}
