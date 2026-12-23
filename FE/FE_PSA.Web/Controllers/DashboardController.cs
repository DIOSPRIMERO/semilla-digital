using System.Security.Claims;
using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Fincas;
using FE_PSA.Web.Models.Panel;
using FE_PSA.Web.Models.Reportes;
using FE_PSA.Web.Models.Visitas;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    // panel de inicio de cada rol
    [Authorize]
    public class DashboardController : Controller
    {
        private const int FilasTabla = 5;
        private const int DiasActividad = 30;

        private readonly ApiCliente _api;

        public DashboardController(ApiCliente api)
        {
            _api = api;
        }

        public Task<IActionResult> Index() => User.FindFirstValue(ClaimTypes.Role) switch
        {
            RolSistema.Admin => MostrarAdministrador(),
            RolSistema.Ingeniero => MostrarIngeniero(),
            _ => MostrarDueno()
        };

        private async Task<IActionResult> MostrarAdministrador()
        {
            var desde = FechaCostaRica.Dia(DateTime.UtcNow).AddDays(-DiasActividad);
            var totales = await _api.GetAsync<PanelAdministradorApi>("api/Panel/Administrador");
            var bitacora = await _api.GetAsync<List<RegistroBitacoraApi>>($"api/Bitacora?desde={desde:yyyy-MM-dd}");
            AvisarError(totales.EsOk ? bitacora.EsOk ? null : bitacora.Message : totales.Message);

            var actividad = (bitacora.Data ?? new List<RegistroBitacoraApi>())
                .Take(FilasTabla)
                .Select(r => new ActividadReciente($"{FechaCostaRica.Fecha(r.FechaHora)} {FechaCostaRica.Hora(r.FechaHora)}",
                    r.NombreUsuario, BitacoraTextos.Accion(r), BitacoraTextos.Entidad(r)))
                .ToList();
            return View("Admin", new PanelAdministradorViewModel(totales.Data ?? new PanelAdministradorApi(), actividad));
        }

        private async Task<IActionResult> MostrarIngeniero()
        {
            var totales = await _api.GetAsync<PanelIngenieroApi>("api/Panel/Ingeniero");
            var visitas = await _api.GetAsync<List<AsignacionIngenieroApi>>("api/Asignacion/Mias?soloActivas=true");
            AvisarError(totales.EsOk ? visitas.EsOk ? null : visitas.Message : totales.Message);

            return View("Ingeniero", new PanelIngenieroViewModel(totales.Data ?? new PanelIngenieroApi(),
                (visitas.Data ?? new List<AsignacionIngenieroApi>()).Take(FilasTabla).ToList()));
        }

        private async Task<IActionResult> MostrarDueno()
        {
            var totales = await _api.GetAsync<PanelDuenoApi>("api/Panel/Dueno");
            var fincas = await _api.GetAsync<List<PropiedadDuenoApi>>("api/Finca/Mias");
            AvisarError(totales.EsOk ? fincas.EsOk ? null : fincas.Message : totales.Message);

            return View("Dueno", new PanelDuenoViewModel(totales.Data ?? new PanelDuenoApi(),
                fincas.Data ?? new List<PropiedadDuenoApi>()));
        }

        private void AvisarError(string? mensaje) => ViewBag.Error = mensaje;
    }
}
