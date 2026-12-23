using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Fincas;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    [Authorize(Roles = RolSistema.Admin)]
    public class FincasAdminController : Controller
    {
        private readonly ApiCliente _api;

        public FincasAdminController(ApiCliente api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Index() => View();

        // todas las fincas para fincasadmin.js
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var respuesta = await _api.GetAsync<List<FincaResumenApi>>("api/ConsultaFinca");
            return Json(respuesta);
        }

        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            ViewData["VolverA"] = Url.Action(nameof(Index));
            var respuesta = await _api.GetAsync<FincaDetalleApi>($"api/ConsultaFinca/{id}");
            if (!respuesta.EsOk)
                ViewBag.Error = respuesta.Message;
            return View(respuesta.Data);
        }
    }
}
