using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // consulta de fincas del administrador y detalle para el ingeniero
    [Route("api/[controller]")]
    [ApiController]
    public class ConsultaFincaController : ControladorBase
    {
        private readonly IConsultaFincaManager _consultaManager;

        public ConsultaFincaController(IConsultaFincaManager consultaManager)
        {
            _consultaManager = consultaManager;
        }

        // GET api/ConsultaFinca
        [HttpGet]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse Listar() => Ejecutar(() => _consultaManager.Listar(ObtenerIdCuenta()));

        // GET api/ConsultaFinca/{id}: el ingeniero solo ve las de la cola y las suyas
        [HttpGet("{idPropiedad:int}")]
        [RequireRole((int)RolEnum.Administrador, (int)RolEnum.Ingeniero)]
        public ApiResponse Detalle(int idPropiedad)
            => Ejecutar(() => _consultaManager.ObtenerDetalle(ObtenerIdCuenta(), idPropiedad));

        // GET api/ConsultaFinca/Planes: planes activos y fincas aprobadas sin activar
        [HttpGet("Planes")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse Planes() => Ejecutar(() => _consultaManager.ListarPlanes(ObtenerIdCuenta()));
    }
}
