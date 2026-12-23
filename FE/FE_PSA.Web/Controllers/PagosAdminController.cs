using System.Text.Json;
using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Pagos;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    [Authorize(Roles = RolSistema.Admin)]
    public class PagosAdminController : Controller
    {
        private readonly ApiCliente _api;

        public PagosAdminController(ApiCliente api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Index() => View();

        // planes activos y fincas aprobadas sin activar, para pagosadmin.js
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var respuesta = await _api.GetAsync<List<PlanPagoApi>>("api/ConsultaFinca/Planes");
            return Json(respuesta);
        }

        // activa el plan de una finca aprobada: la finca pasa a Activa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activar([FromBody] SolicitudActivarPlan solicitud)
        {
            var respuesta = await _api.PostAsync<JsonElement>("api/Pago/generacion-planes",
                new { idPropiedad = solicitud.IdPropiedad, idVersionTecnica = solicitud.IdVersionTecnica });
            return Json(respuesta.EsOk
                ? new ApiRespuesta<object> { Result = "ok", Message = "El plan quedó activo. El primer pago se genera el próximo mes." }
                : ApiRespuesta<object>.Error(respuesta.Message));
        }

        // genera los pagos simulados de este mes; los que ya existen no se repiten
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerarMes()
        {
            var respuesta = await _api.PostAsync<GeneracionMensualApi>("api/Pago/generacion-mensual");
            if (respuesta.Data is null)
                return Json(ApiRespuesta<object>.Error(respuesta.Message));

            var creados = respuesta.Data.Pagos.Count(p => p.Creado);
            var mensaje = creados == 0 ? "No había pagos pendientes este mes." : $"Pagos generados: {creados}.";
            if (respuesta.Data.Fallos.Count > 0)
                mensaje += $" Planes con error: {respuesta.Data.Fallos.Count}. {respuesta.Data.Fallos[0].Mensaje}";

            return Json(new ApiRespuesta<object> { Result = respuesta.Data.Fallos.Count > 0 ? "error" : "ok", Message = mensaje });
        }
    }
}
