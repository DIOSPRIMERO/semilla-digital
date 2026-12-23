using System.Globalization;
using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Reportes;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers;

public class ReportesController : Controller
{
    private static readonly IReadOnlyList<MesReporteViewModel> Meses = Array.AsReadOnly(new[]
    {
        new MesReporteViewModel(1, "Enero"), new(2, "Febrero"), new(3, "Marzo"), new(4, "Abril"),
        new(5, "Mayo"), new(6, "Junio"), new(7, "Julio"), new(8, "Agosto"),
        new(9, "Septiembre"), new(10, "Octubre"), new(11, "Noviembre"), new(12, "Diciembre")
    });

    private readonly ApiCliente _api;

    public ReportesController(ApiCliente api)
    {
        _api = api;
    }

    // task 131: reporte del ingeniero con filtro mensual o anual
    [HttpGet]
    [Authorize(Roles = RolSistema.Ingeniero)]
    public async Task<IActionResult> Index(string? periodo, int? mes, int? anio)
    {
        var hoy = DateTime.Today;
        var periodoSeleccionado = periodo == "anual" ? "anual" : "mensual";
        var mesSeleccionado = mes is >= 1 and <= 12 ? mes.Value : hoy.Month;
        var anioSeleccionado = anio is >= 2000 and <= 2100 ? anio.Value : hoy.Year;

        var url = $"api/Reporte/Ingeniero?periodo={periodoSeleccionado}&anio={anioSeleccionado}";
        if (periodoSeleccionado == "mensual")
            url += $"&mes={mesSeleccionado}";

        var respuesta = await _api.GetAsync<List<FincaReporteApi>>(url);
        if (!respuesta.EsOk)
            ViewBag.Error = respuesta.Message;

        var fincas = (respuesta.Data ?? new List<FincaReporteApi>())
            .Select(f => new FincaEvaluadaViewModel(f.Finca, f.Provincia, f.Canton, f.Distrito, f.Hectareas,
                FechaCostaRica.Dia(f.FechaEvaluacion), f.Resultado == "Aprobada"))
            .ToList();

        // los últimos cinco años para el selector
        var anios = Enumerable.Range(hoy.Year - 4, 5).Append(anioSeleccionado).Distinct().OrderDescending().ToList();

        return View(new ReporteFincasViewModel(periodoSeleccionado, mesSeleccionado, anioSeleccionado, Meses, anios, fincas));
    }

    // reporte de auditoría
    [Authorize(Roles = RolSistema.Admin)]
    public IActionResult ReporteAuditoria()
    {
        return View();
    }

    // usuarios y acciones para los filtros del reporte de auditoría
    [HttpGet]
    [Authorize(Roles = RolSistema.Admin)]
    public async Task<IActionResult> FiltrosAuditoria()
    {
        var respuesta = await _api.GetAsync<FiltrosBitacoraApi>("api/Bitacora/Filtros");
        if (!respuesta.EsOk)
            return Json(ApiRespuesta<object>.Error(respuesta.Message));

        return Json(new ApiRespuesta<object>
        {
            Result = "ok",
            Data = new
            {
                usuarios = respuesta.Data!.Usuarios.Select(u => new { id = u.Id, nombre = u.Nombre }),
                acciones = respuesta.Data.Acciones
                    .Select(a => new { valor = a, texto = BitacoraTextos.Accion(a) })
                    .OrderBy(a => a.texto, StringComparer.CurrentCulture)
            }
        });
    }

    // registros del reporte de auditoría, ya con fechas en hora de Costa Rica y textos para mostrar
    // desde y hasta son días de Costa Rica (yyyy-MM-dd)
    [HttpGet]
    [Authorize(Roles = RolSistema.Admin)]
    public async Task<IActionResult> DatosAuditoria(string? desde, string? hasta, int? idCuenta, string? accion)
    {
        var parametros = new List<string>();
        if (!string.IsNullOrWhiteSpace(desde)) parametros.Add("desde=" + Uri.EscapeDataString(desde));
        if (!string.IsNullOrWhiteSpace(hasta)) parametros.Add("hasta=" + Uri.EscapeDataString(hasta));
        if (idCuenta.HasValue) parametros.Add("idCuenta=" + idCuenta.Value.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(accion)) parametros.Add("accion=" + Uri.EscapeDataString(accion));
        var url = "api/Bitacora" + (parametros.Count > 0 ? "?" + string.Join("&", parametros) : string.Empty);

        var respuesta = await _api.GetAsync<List<RegistroBitacoraApi>>(url);
        if (!respuesta.EsOk)
            return Json(ApiRespuesta<object>.Error(respuesta.Message));

        return Json(new ApiRespuesta<object>
        {
            Result = "ok",
            Message = respuesta.Message,
            Data = respuesta.Data!.Select(r => new
            {
                fecha = FechaCostaRica.Fecha(r.FechaHora),
                hora = FechaCostaRica.Hora(r.FechaHora),
                usuario = r.NombreUsuario,
                rol = BitacoraTextos.Rol(r.NombreRol),
                accion = BitacoraTextos.Accion(r),
                entidad = BitacoraTextos.Entidad(r)
            })
        });
    }

    // reporte financiero por ubicación
    [Authorize(Roles = RolSistema.Admin)]
    public IActionResult ReporteFinanciero()
    {
        return View();
    }

    // meses con pagos registrados, para las listas de mes y año del reporte financiero
    [HttpGet]
    [Authorize(Roles = RolSistema.Admin)]
    public async Task<IActionResult> PeriodosFinanciero()
    {
        var respuesta = await _api.GetAsync<List<PeriodoPagoApi>>("api/ReporteFinanciero/Periodos");
        if (!respuesta.EsOk)
            return Json(ApiRespuesta<object>.Error(respuesta.Message));

        return Json(new ApiRespuesta<object>
        {
            Result = "ok",
            Data = respuesta.Data!.Select(p => new { anio = p.Anio, mes = p.Mes })
        });
    }

    // montos pagados del mes por distrito; los filtros de ubicación son opcionales y bajan por niveles
    [HttpGet]
    [Authorize(Roles = RolSistema.Admin)]
    public async Task<IActionResult> DatosFinanciero(int anio, int mes, string? provincia, string? canton, string? distrito)
    {
        var parametros = new List<string>
        {
            "anio=" + anio.ToString(CultureInfo.InvariantCulture),
            "mes=" + mes.ToString(CultureInfo.InvariantCulture)
        };
        if (!string.IsNullOrWhiteSpace(provincia)) parametros.Add("provincia=" + Uri.EscapeDataString(provincia));
        if (!string.IsNullOrWhiteSpace(canton)) parametros.Add("canton=" + Uri.EscapeDataString(canton));
        if (!string.IsNullOrWhiteSpace(distrito)) parametros.Add("distrito=" + Uri.EscapeDataString(distrito));

        var respuesta = await _api.GetAsync<List<MontoPagoUbicacionApi>>("api/ReporteFinanciero?" + string.Join("&", parametros));
        if (!respuesta.EsOk)
            return Json(ApiRespuesta<object>.Error(respuesta.Message));

        return Json(new ApiRespuesta<object>
        {
            Result = "ok",
            Message = respuesta.Message,
            Data = respuesta.Data!.Select(m => new
            {
                provincia = m.Provincia,
                canton = m.Canton,
                distrito = m.Distrito,
                fincas = m.Fincas,
                monto = m.MontoNeto
            })
        });
    }
}
