using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CatalogoController : ControladorBase
    {
        private readonly ICatalogoManager _catalogoManager;

        public CatalogoController(ICatalogoManager catalogoManager)
        {
            _catalogoManager = catalogoManager;
        }

        // GET api/Catalogo
        [HttpGet]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse Listar() => Ejecutar(() => _catalogoManager.Listar(soloActivos: false));

        // GET api/Catalogo/Activos: opciones de los formularios
        [HttpGet("Activos")]
        [RequireRole((int)RolEnum.Dueno, (int)RolEnum.Ingeniero, (int)RolEnum.Administrador)]
        public ApiResponse Activos() => Ejecutar(() => _catalogoManager.Listar(soloActivos: true));

        // POST api/Catalogo
        [HttpPost]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse Agregar([FromBody] SolicitudCatalogoItem solicitud)
            => Ejecutar(() => _catalogoManager.Guardar(ObtenerIdCuenta(), null, solicitud), "El ítem se agregó al catálogo.");

        // PUT api/Catalogo/{id}
        [HttpPut("{id:int}")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse Editar(int id, [FromBody] SolicitudCatalogoItem solicitud)
            => Ejecutar(() => _catalogoManager.Guardar(ObtenerIdCuenta(), id, solicitud), "Los cambios se guardaron.");

        // POST api/Catalogo/{id}/Estado
        [HttpPost("{id:int}/Estado")]
        [RequireRole((int)RolEnum.Administrador)]
        public ApiResponse CambiarEstado(int id, [FromBody] SolicitudEstadoCatalogo solicitud)
            => Ejecutar(() => _catalogoManager.CambiarEstado(ObtenerIdCuenta(), id, solicitud.Activo),
                solicitud.Activo ? "El ítem se activó." : "El ítem se desactivó.");
    }
}
