using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // simulador de pago: no guarda nada
    [Route("api/[controller]")]
    [ApiController]
    public class SimuladorController : ControladorBase
    {
        private readonly ISimuladorManager _simuladorManager;

        public SimuladorController(ISimuladorManager simuladorManager)
        {
            _simuladorManager = simuladorManager;
        }

        // POST api/Simulador
        [HttpPost]
        [RequireRole((int)RolEnum.Dueno, (int)RolEnum.Administrador)]
        public ApiResponse Simular([FromBody] SolicitudSimulacion solicitud)
            => Ejecutar(() => _simuladorManager.Simular(solicitud));
    }
}
