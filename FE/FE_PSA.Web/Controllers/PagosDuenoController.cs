using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Pagos;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    [Authorize(Roles = RolSistema.Dueno)]
    public class PagosDuenoController : Controller
    {
        private readonly ApiCliente _api;

        public PagosDuenoController(ApiCliente api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Index() => View();

        [HttpGet]
        public IActionResult Reporte() => View();

        // historial de pagos de una finca del propietario; responde JSON para pagosdueno.js y reportepago.js
        [HttpGet]
        public async Task<IActionResult> Historial(int id)
        {
            var respuesta = await _api.GetAsync<List<HistorialPagoApi>>($"api/Pago/historial/{id}");
            return Json(respuesta);
        }
    }
}
