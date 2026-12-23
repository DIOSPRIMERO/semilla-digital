using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Configuracion;
using FE_PSA.Web.Models.Fincas;
using FE_PSA.Web.Models.Visitas;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers;

public class VisitasController : Controller
{
    private static readonly IReadOnlyList<FiltroVisitasViewModel> Filtros = Array.AsReadOnly(new[]
    {
        new FiltroVisitasViewModel("todas", "Todas"),
        new FiltroVisitasViewModel("asignadas", "Asignadas"),
        new FiltroVisitasViewModel("en-evaluacion", "En evaluación"),
        new FiltroVisitasViewModel("evaluadas", "Evaluadas")
    });

    private readonly ApiCliente _api;

    public VisitasController(ApiCliente api)
    {
        _api = api;
    }

    // Mis visitas del ingeniero; las declinadas y canceladas ya no son suyas y no se muestran
    [HttpGet]
    [Authorize(Roles = RolSistema.Ingeniero)]
    public async Task<IActionResult> Index(string? estado)
    {
        var respuesta = await _api.GetAsync<List<AsignacionIngenieroApi>>("api/Asignacion/Mias?soloActivas=false");
        if (!respuesta.EsOk)
            ViewBag.Error = respuesta.Message;
        // mensaje de la evaluación cuando no se pudo abrir
        else if (TempData["Error"] is string error)
            ViewBag.Error = error;

        var visitas = (respuesta.Data ?? new List<AsignacionIngenieroApi>())
            .Where(a => a.Estado is not ("Declinada" or "Cancelada"))
            .Select(CrearVisita)
            .ToList();

        var seleccionado = Filtros.Any(f => f.Valor == estado) ? estado! : "todas";
        var filtradas = seleccionado == "todas" ? visitas : visitas.Where(v => v.Categoria == seleccionado).ToList();
        return View(new MisVisitasViewModel(seleccionado, Filtros, filtradas));
    }

    // el ingeniero acepta o declina una asignación del administrador; responde JSON para mis-visitas.js
    [HttpPost]
    [Authorize(Roles = RolSistema.Ingeniero)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Responder([FromBody] SolicitudResponder solicitud)
    {
        var respuesta = await _api.PostAsync<object>($"api/Asignacion/{solicitud.IdAsignacion}/Responder",
            new { acepta = solicitud.Acepta, motivo = solicitud.Motivo });
        return Json(respuesta);
    }

    [HttpGet]
    [Authorize(Roles = RolSistema.Ingeniero)]
    public Task<IActionResult> Evaluacion(int id) => MostrarEvaluacionAsync(id, "evaluacion");

    [HttpGet]
    [Authorize(Roles = RolSistema.Ingeniero)]
    public Task<IActionResult> Resolucion(int id) => MostrarEvaluacionAsync(id, "resolucion");

    // guarda el formulario de evaluación (borrador o antes de pasar a la resolución); responde JSON para evaluacion-finca.js
    [HttpPost]
    [Authorize(Roles = RolSistema.Ingeniero)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarEvaluacion([FromBody] SolicitudGuardarEvaluacion solicitud)
    {
        if (solicitud is null || solicitud.IdAsignacion <= 0)
            return Json(ApiRespuesta<object>.Error("Indica la visita que deseas guardar."));

        var (cuerpo, error) = EvaluacionMapeo.CrearSolicitudApi(solicitud);
        if (error is not null)
            return Json(ApiRespuesta<object>.Error(error));

        // el API valida que la visita sea de la cuenta de la sesión
        var respuesta = await _api.PostAsync<VersionTecnicaApi>($"api/Evaluacion/{solicitud.IdAsignacion}", cuerpo);
        if (!respuesta.EsOk)
            return Json(ApiRespuesta<object>.Error(respuesta.Message));

        // las fotos se guardan después porque necesitan la versión técnica
        var version = respuesta.Data!;
        var aviso = respuesta.Message;
        var guardadas = new List<string>();
        if (solicitud.Fotos is { Count: > 0 })
        {
            var fotos = await _api.PostAsync<List<EvidenciaApi>>("api/Evidencia/RegistrarEvidencias",
                new { idVersionTecnica = version.Id, fotos = solicitud.Fotos });
            if (!fotos.EsOk)
                return Json(ApiRespuesta<object>.Error("El formulario se guardó, pero las fotografías no. " + fotos.Message));
            guardadas = solicitud.Fotos.Select(f => f.PublicIdCloudinary).ToList();
        }

        var nombre = User.FindFirstValue(ClaimTypes.Name) ?? "usted";
        return Json(new ApiRespuesta<object>
        {
            Result = "ok",
            Message = aviso,
            Data = new
            {
                ultimoGuardado = EvaluacionMapeo.UltimoGuardado(nombre, version.FechaEvaluacion),
                fotosGuardadas = guardadas
            }
        });
    }

    // registra la decisión sobre la última versión guardada; al aprobar, el API calcula el pago en la misma transacción
    [HttpPost]
    [Authorize(Roles = RolSistema.Ingeniero)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolver([FromBody] SolicitudResolver solicitud)
    {
        if (solicitud is null || solicitud.IdAsignacion <= 0)
            return Json(ApiRespuesta<object>.Error("Indica la visita que deseas resolver."));
        if (!solicitud.Aprobar && string.IsNullOrWhiteSpace(solicitud.Motivo))
            return Json(ApiRespuesta<object>.Error("Ingresa el motivo para rechazar la finca."));

        var respuesta = await _api.PostAsync<JsonElement?>("api/Visita/RegistrarResolucion", new
        {
            idAsignacion = solicitud.IdAsignacion,
            resultado = solicitud.Aprobar ? "Aprobada" : "Rechazada",
            motivoRechazo = solicitud.Aprobar ? null : solicitud.Motivo!.Trim()
        });
        return Json(respuesta.EsOk
            ? new ApiRespuesta<object> { Result = "ok", Message = solicitud.Aprobar ? "La finca quedó aprobada." : "La finca quedó rechazada." }
            : ApiRespuesta<object>.Error(respuesta.Message));
    }

    // pantalla Visitas del administrador: cola, asignadas y en evaluación
    [Authorize(Roles = RolSistema.Admin)]
    public IActionResult AsignacionVisitas()
    {
        return View();
    }

    // datos de la pantalla del administrador, ya con fechas en hora de Costa Rica
    [HttpGet]
    [Authorize(Roles = RolSistema.Admin)]
    public async Task<IActionResult> DatosAsignacion()
    {
        var cola = await _api.GetAsync<List<PropiedadColaApi>>("api/Cola");
        var activas = await _api.GetAsync<List<AsignacionActivaApi>>("api/Asignacion/Activas");
        var ingenieros = await _api.GetAsync<List<IngenieroActivoApi>>("api/Asignacion/Ingenieros");
        var fincas = await _api.GetAsync<List<FincaResumenApi>>("api/ConsultaFinca");

        if (!cola.EsOk) return Json(ApiRespuesta<object>.Error(cola.Message));
        if (!activas.EsOk) return Json(ApiRespuesta<object>.Error(activas.Message));
        if (!ingenieros.EsOk) return Json(ApiRespuesta<object>.Error(ingenieros.Message));
        if (!fincas.EsOk) return Json(ApiRespuesta<object>.Error(fincas.Message));

        return Json(new ApiRespuesta<object>
        {
            Result = "ok",
            Data = new
            {
                pendientes = cola.Data!.Select(f => new
                {
                    idPropiedad = f.Id,
                    nombre = TextosFinca.Nombre(f.Nombre, f.Id),
                    ubicacion = $"{f.Canton}, {f.Distrito}",
                    provincia = f.Provincia,
                    hectareas = f.Hectareas.ToString("0.0###", CultureInfo.InvariantCulture),
                    fechaRegistro = FechaCostaRica.Fecha(f.FechaEnvio),
                    rechazoPrevio = f.RechazoFecha is null ? null : new
                    {
                        ingeniero = f.RechazoIngeniero,
                        fecha = FechaCostaRica.Fecha(f.RechazoFecha.Value),
                        hora = FechaCostaRica.Hora(f.RechazoFecha.Value),
                        motivo = f.RechazoMotivo
                    }
                }),
                asignadas = activas.Data!.Select(a => new
                {
                    idAsignacion = a.Id,
                    idPropiedad = a.IdPropiedad,
                    nombre = TextosFinca.Nombre(a.Nombre, a.IdPropiedad),
                    ubicacion = $"{a.Canton}, {a.Distrito}",
                    idIngeniero = a.IdCuentaIngeniero,
                    ingeniero = a.NombreIngeniero,
                    fechaAsignacion = FechaCostaRica.Fecha(a.FechaAsignacion),
                    diasTranscurridos = a.DiasTranscurridos,
                    // pestaña: EnVisita va a "En evaluación"; pendiente y aceptada, a "Asignadas"
                    pestana = a.Estado == "EnVisita" ? "EnEvaluacion" : "Asignada",
                    estado = a.Estado
                }),
                evaluadas = fincas.Data!.Where(f => f.Estado is "Aprobada" or "Rechazada" or "Activa").Select(f => new
                {
                    idPropiedad = f.Id,
                    nombre = TextosFinca.Nombre(f.Nombre, f.Id),
                    ubicacion = $"{f.Canton}, {f.Distrito}",
                    propietario = f.Propietario,
                    estado = f.Estado
                }),
                ingenieros = ingenieros.Data!.Select(i => new
                {
                    id = i.Id,
                    nombre = i.Nombre,
                    asignacionesActivas = i.AsignacionesActivas
                })
            }
        });
    }

    [HttpPost]
    [Authorize(Roles = RolSistema.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Asignar([FromBody] SolicitudAsignar solicitud)
    {
        var respuesta = await _api.PostAsync<object>("api/Asignacion",
            new { idPropiedad = solicitud.IdPropiedad, idCuentaIngeniero = solicitud.IdCuentaIngeniero });
        return Json(respuesta);
    }

    [HttpPost]
    [Authorize(Roles = RolSistema.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reasignar([FromBody] SolicitudReasignar solicitud)
    {
        var respuesta = await _api.PostAsync<object>($"api/Asignacion/{solicitud.IdAsignacion}/Reasignar",
            new { idCuentaIngenieroNuevo = solicitud.IdCuentaIngenieroNuevo, motivo = solicitud.Motivo });
        return Json(respuesta);
    }

    // la evaluación solo la abre el ingeniero que tiene la finca aceptada o en visita
    private async Task<IActionResult> MostrarEvaluacionAsync(int idPropiedad, string paso)
    {
        var asignaciones = await _api.GetAsync<List<AsignacionIngenieroApi>>("api/Asignacion/Mias?soloActivas=true");
        var asignacion = asignaciones.Data?.FirstOrDefault(a => a.IdPropiedad == idPropiedad && a.Estado is ("Aceptada" or "EnVisita"));
        if (asignacion is null)
            return RedirectToAction("AccesoDenegado", "Account");

        var evaluacion = await _api.GetAsync<EvaluacionApi>($"api/Evaluacion/{asignacion.Id}");
        if (!evaluacion.EsOk || evaluacion.Data is null)
        {
            TempData["Error"] = evaluacion.Message;
            return RedirectToAction(nameof(Index));
        }

        // las fotos ya guardadas y los usos de suelo del catálogo; si alguna consulta falla se puede seguir evaluando
        var idVersion = evaluacion.Data.VersionTecnica?.Id;
        var evidencias = idVersion is null ? null : await _api.GetAsync<List<EvidenciaApi>>($"api/Evidencia/ObtenerEvidencias/{idVersion}");
        var catalogos = await _api.GetAsync<List<CatalogoItemApi>>("api/Catalogo/Activos");
        var usosSuelo = catalogos.Data?.Where(c => c.Catalogo == "UsoSuelo").Select(c => c.Descripcion).ToList();

        return View("Evaluacion", EvaluacionMapeo.CrearModelo(evaluacion.Data, paso, usosSuelo, evidencias?.Data));
    }

    private static VisitaViewModel CrearVisita(AsignacionIngenieroApi a)
    {
        var (estado, categoria, icono) = a.Estado switch
        {
            "PendienteAceptacion" => ("Asignada (por aceptar)", "asignadas", "➜"),
            "Aceptada" => ("Asignada", "asignadas", "➜"),
            "EnVisita" => ("En evaluación", "en-evaluacion", "◷"),
            "Completada" => ("Evaluada", "evaluadas", "✓"),
            _ => (a.Estado, "asignadas", "•")
        };
        var origen = a.TipoAsignacion == "Administrativa" ? "Asignada por el administrador" : "Voluntaria";

        return new VisitaViewModel(
            a.IdPropiedad.ToString(CultureInfo.InvariantCulture), TextosFinca.Nombre(a.Nombre, a.IdPropiedad),
            $"{a.Canton}, {a.Distrito}", a.Hectareas, origen, estado, categoria, icono,
            PorAceptar: a.Estado == "PendienteAceptacion", IdAsignacion: a.Id);
    }
}
