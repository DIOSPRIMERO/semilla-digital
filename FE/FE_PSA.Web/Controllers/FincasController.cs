using System.Globalization;
using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Fincas;
using FE_PSA.Web.Models.Visitas;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    public class FincasController : Controller
    {
        private readonly ApiCliente _api;

        public FincasController(ApiCliente api)
        {
            _api = api;
        }

        // cola de fincas del ingeniero: pendientes sin asignación activa, de la más antigua a la más reciente
        [Authorize(Roles = RolSistema.Ingeniero)]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var respuesta = await _api.GetAsync<List<PropiedadColaApi>>("api/Cola");
            if (!respuesta.EsOk)
                ViewBag.Error = respuesta.Message;

            var fincas = (respuesta.Data ?? new List<PropiedadColaApi>())
                .Select(f => new FincaPendienteViewModel(
                    f.Id.ToString(CultureInfo.InvariantCulture), TextosFinca.Nombre(f.Nombre, f.Id), f.Provincia, f.Canton, f.Distrito,
                    f.Hectareas, FechaCostaRica.Dia(f.FechaEnvio)))
                .ToList();
            return View(new ColaFincasViewModel(fincas, fincas.Count));
        }

        // el ingeniero toma una finca de la cola; responde JSON para cola-fincas.js
        [Authorize(Roles = RolSistema.Ingeniero)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tomar(int id)
        {
            var respuesta = await _api.PostAsync<object>($"api/Cola/{id}/Tomar");
            return Json(respuesta);
        }

        // detalle de una finca para el ingeniero: las de la cola y las que tiene o tuvo asignadas
        // el API niega las de otro ingeniero
        [Authorize(Roles = RolSistema.Ingeniero)]
        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            var respuesta = await _api.GetAsync<FincaDetalleApi>($"api/ConsultaFinca/{id}");
            if (!respuesta.EsOk)
                ViewBag.Error = respuesta.Message;
            return View(respuesta.Data);
        }

        // tasks 79 a 81: clima y elevación del punto registrado; responde JSON para detalle-finca.js
        [Authorize(Roles = RolSistema.Ingeniero)]
        [HttpGet]
        public async Task<IActionResult> ConsultaExterna(int id)
        {
            var respuesta = await _api.GetAsync<ConsultaExternaApi>($"api/ConsultaExterna/{id}");
            return Json(respuesta);
        }

        [Authorize(Roles = RolSistema.Dueno)]
        public IActionResult MisFincas() { return View(); }

        // fincas del propietario para misfincas.js: responde el mismo { result, data, message } del API
        [Authorize(Roles = RolSistema.Dueno)]
        [HttpGet]
        public async Task<IActionResult> ListarMisFincas()
        {
            var respuesta = await _api.GetAsync<List<PropiedadDuenoApi>>("api/Finca/Mias");
            return Json(respuesta);
        }

        // resultado de la evaluación de una finca del propietario para detallefinca.js; data es nula si aún no hay evaluación
        [Authorize(Roles = RolSistema.Dueno)]
        [HttpGet]
        public async Task<IActionResult> ObtenerEvaluacion(int id)
        {
            var respuesta = await _api.GetAsync<ResultadoEvaluacionDuenoApi>($"api/Finca/{id}/evaluacion");
            return Json(respuesta);
        }

        // envíos de una finca del propietario, del más reciente al primero: detalle y reenvío
        [Authorize(Roles = RolSistema.Dueno)]
        [HttpGet]
        public async Task<IActionResult> ObtenerDeclaraciones(int id)
        {
            var respuesta = await _api.GetAsync<List<DeclaracionGuardadaApi>>($"api/Finca/{id}/declaraciones");
            return Json(respuesta);
        }

        [Authorize(Roles = RolSistema.Dueno)]
        [HttpGet]
        public IActionResult Registrar() { return View(); }

        // envía la declaración de una finca nueva o el reenvío de una rechazada; responde JSON para registrarfinca.js
        // la cuenta del dueño la agrega ApiCliente desde la sesión, nunca viaja en el cuerpo
        [Authorize(Roles = RolSistema.Dueno)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar([FromBody] SolicitudDeclaracionFinca? datos)
        {
            if (datos is null)
                return Json(ApiRespuesta<object>.Error("Debe enviar los datos de la finca."));

            var respuesta = await _api.PostAsync<ResultadoDeclaracionApi>("api/Finca/EnviarDeclaracion", datos);
            return Json(respuesta);
        }

        [Authorize(Roles = RolSistema.Dueno)]
        public IActionResult DetalleDueno() { return View(); }
    }
}
