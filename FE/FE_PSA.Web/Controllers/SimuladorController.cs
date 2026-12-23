using System.Text.Json;
using FE_PSA.Web.Models;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    // simulador de pago del dueño: el cálculo lo hace el API con los parámetros vigentes
    [Authorize(Roles = RolSistema.Dueno)]
    public class SimuladorController : Controller
    {
        private readonly ApiCliente _api;

        public SimuladorController(ApiCliente api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Index() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Calcular([FromBody] JsonElement datos)
            => Json(await _api.PostAsync<JsonElement?>("api/Simulador", datos));
    }
}
