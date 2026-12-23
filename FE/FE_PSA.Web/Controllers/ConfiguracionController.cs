using System.Text.Json;
using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Configuracion;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    [Authorize(Roles = RolSistema.Admin)]
    public class ConfiguracionController : Controller
    {
        private readonly ApiCliente _api;

        public ConfiguracionController(ApiCliente api)
        {
            _api = api;
        }

        #region Catálogos

        [HttpGet]
        public IActionResult Catalogos() => View();

        [HttpGet]
        public async Task<IActionResult> ListarCatalogos()
            => Json(await _api.GetAsync<List<CatalogoItemApi>>("api/Catalogo"));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarItem([FromBody] SolicitudGuardarItem solicitud)
        {
            var cuerpo = new { catalogo = solicitud.Catalogo ?? "", codigo = solicitud.Codigo ?? "", descripcion = solicitud.Descripcion ?? "" };
            var respuesta = solicitud.Id > 0
                ? await _api.PutAsync<CatalogoItemApi>($"api/Catalogo/{solicitud.Id}", cuerpo)
                : await _api.PostAsync<CatalogoItemApi>("api/Catalogo", cuerpo);
            return Json(respuesta);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstadoItem([FromBody] SolicitudEstadoItem solicitud)
            => Json(await _api.PostAsync<CatalogoItemApi>($"api/Catalogo/{solicitud.Id}/Estado", new { activo = solicitud.Activo }));

        #endregion

        #region Parámetros de pago

        [HttpGet]
        public IActionResult Parametros() => View();

        // valores vigentes e historial para parametros.js
        [HttpGet]
        public async Task<IActionResult> DatosParametros()
        {
            var vigente = await _api.GetAsync<ParametrosPagoApi>("api/Configuracion/pago/vigente");
            if (!vigente.EsOk) return Json(ApiRespuesta<object>.Error(vigente.Message));

            var historial = await _api.GetAsync<List<CambioConfiguracionApi>>("api/Configuracion/pago/historial");
            if (!historial.EsOk) return Json(ApiRespuesta<object>.Error(historial.Message));

            return Json(new ApiRespuesta<object>
            {
                Result = "ok",
                Data = new
                {
                    vigente = vigente.Data,
                    historial = historial.Data!.Select(c => new
                    {
                        fecha = FechaCostaRica.Fecha(c.Fecha),
                        usuario = c.Usuario,
                        parametro = c.Parametro,
                        antes = c.Antes,
                        despues = c.Despues
                    })
                }
            });
        }

        // el API guarda la tarifa, las bonificaciones y las deducciones por separado y cada una crea una versión
        // solo se envían los grupos que cambiaron, siempre sobre la última versión
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuardarParametros([FromBody] ParametrosPagoApi nuevos)
        {
            var consulta = await _api.GetAsync<ParametrosPagoApi>("api/Configuracion/pago/vigente");
            if (!consulta.EsOk) return Json(ApiRespuesta<object>.Error(consulta.Message));

            var actual = consulta.Data!;
            if (actual.Id != nuevos.Id)
                return Json(ApiRespuesta<object>.Error("Otra persona cambió los parámetros. Recargue la página antes de guardar."));

            var version = actual.Id;
            var guardados = 0;

            if (nuevos.TarifaPorHectarea != actual.TarifaPorHectarea)
            {
                var error = await GuardarGrupo("tarifa", new { idConfiguracionEsperada = version, nuevos.TarifaPorHectarea });
                if (error is not null) return Json(ApiRespuesta<object>.Error(error));
            }

            if (Bonificaciones(nuevos) != Bonificaciones(actual))
            {
                var error = await GuardarGrupo("bonificaciones", new
                {
                    idConfiguracionEsperada = version,
                    nuevos.BonificacionBosquePrimarioPct,
                    nuevos.BonificacionBosqueSecundarioPct,
                    nuevos.BonificacionPlantacionPct,
                    nuevos.BonificacionRiosQuebradasPct,
                    nuevos.BonificacionPorNacientePct,
                    nuevos.BonificacionPendienteInclinadaPct,
                    nuevos.BonificacionPendienteMuyInclinadaPct,
                    nuevos.TopeBonificacionPct
                });
                if (error is not null) return Json(ApiRespuesta<object>.Error(error));
            }

            if ((nuevos.DeduccionPlataformaPct, nuevos.DeduccionIngenieroPct) != (actual.DeduccionPlataformaPct, actual.DeduccionIngenieroPct))
            {
                var error = await GuardarGrupo("deducciones",
                    new { idConfiguracionEsperada = version, nuevos.DeduccionPlataformaPct, nuevos.DeduccionIngenieroPct });
                if (error is not null) return Json(ApiRespuesta<object>.Error(error));
            }

            return Json(new ApiRespuesta<object>
            {
                Result = "ok",
                Message = guardados == 0 ? "No hay cambios para guardar." : "Parámetros guardados. Se aplican a las fincas que se aprueben desde ahora."
            });

            async Task<string?> GuardarGrupo(string grupo, object cuerpo)
            {
                var respuesta = await _api.PutAsync<JsonElement>($"api/Configuracion/pago/{grupo}", cuerpo);
                if (!respuesta.EsOk)
                    return guardados == 0 ? respuesta.Message : "Se guardó solo una parte de los cambios. " + respuesta.Message;
                version = respuesta.Data.GetProperty("id").GetInt32();
                guardados++;
                return null;
            }
        }

        private static (decimal?, decimal?, decimal?, decimal?, decimal?, decimal?, decimal?, decimal?) Bonificaciones(ParametrosPagoApi p)
            => (p.BonificacionBosquePrimarioPct, p.BonificacionBosqueSecundarioPct, p.BonificacionPlantacionPct, p.BonificacionRiosQuebradasPct,
                p.BonificacionPorNacientePct, p.BonificacionPendienteInclinadaPct, p.BonificacionPendienteMuyInclinadaPct, p.TopeBonificacionPct);

        #endregion
    }
}
