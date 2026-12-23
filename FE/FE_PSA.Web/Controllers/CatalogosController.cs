using FE_PSA.Web.Models.Configuracion;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    // opciones activas para los formularios de cualquier rol (comun/catalogos.js)
    [Authorize]
    public class CatalogosController : Controller
    {
        private readonly ApiCliente _api;

        public CatalogosController(ApiCliente api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Activos() => Json(await _api.GetAsync<List<CatalogoItemApi>>("api/Catalogo/Activos"));
    }
}
