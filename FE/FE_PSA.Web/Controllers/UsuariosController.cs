using FE_PSA.Web.Models;
using FE_PSA.Web.Models.Usuarios;
using FE_PSA.Web.Models.Visitas;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    [Authorize(Roles = RolSistema.Admin)]
    public class UsuariosController : Controller
    {
        private readonly ApiCliente _api;

        public UsuariosController(ApiCliente api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult GestionUsuarios()
        {
            return View();
        }

        // lista de usuarios para gestionusuarios.js: responde el mismo { result, data, message } del API
        [HttpGet]
        public async Task<IActionResult> ListarUsuarios()
        {
            var respuesta = await _api.GetAsync<List<UsuarioResumenApi>>("api/GestionUsuario");
            return Json(respuesta);
        }

        private static readonly HashSet<string> AccionesEstado = new() { "Desactivar", "Activar", "Aprobar", "Rechazar" };

        // desactiva, activa, aprueba o rechaza una cuenta; solo se aceptan las acciones de la lista
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado([FromBody] SolicitudCambiarEstado solicitud)
        {
            if (solicitud.Id <= 0 || !AccionesEstado.Contains(solicitud.Accion))
                return Json(ApiRespuesta<object>.Error("La acción solicitada no es válida."));

            var respuesta = await _api.PostAsync<object>($"api/GestionUsuario/{solicitud.Id}/{solicitud.Accion}");
            return Json(respuesta);
        }

        // detalle de usuario: el API no tiene un GET por id, así que se busca en la lista (GET api/GestionUsuario)
        [HttpGet]
        public async Task<IActionResult> DetalleUsuario(int id)
        {
            var respuesta = await _api.GetAsync<List<UsuarioResumenApi>>("api/GestionUsuario");
            if (!respuesta.EsOk)
            {
                ViewBag.Error = respuesta.Message;
                return View((UsuarioResumenApi?)null);
            }

            var usuario = respuesta.Data?.FirstOrDefault(u => u.Id == id);
            if (usuario is null)
            {
                ViewBag.Error = "No se encontró el usuario.";
                return View((UsuarioResumenApi?)null);
            }

            return View(usuario);
        }

        // crea la cuenta o guarda sus datos; el rol se cambia aparte porque el API lo valida con otras reglas
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guardar([FromBody] SolicitudGuardarUsuario solicitud)
        {
            if (solicitud.Id <= 0)
                return Json(await _api.PostAsync<object>("api/GestionUsuario", new
                {
                    solicitud.IdRol,
                    TipoDocumento = solicitud.TipoDocumento ?? "",
                    Identificacion = solicitud.Identificacion ?? "",
                    Nombre = solicitud.Nombre ?? "",
                    Correo = solicitud.Correo ?? "",
                    Clave = solicitud.Clave ?? ""
                }));

            var usuarios = await _api.GetAsync<List<UsuarioResumenApi>>("api/GestionUsuario");
            var actual = usuarios.Data?.FirstOrDefault(u => u.Id == solicitud.Id);
            if (actual is null)
                return Json(ApiRespuesta<object>.Error(usuarios.EsOk ? "No se encontró el usuario." : usuarios.Message));

            // primero el rol: si las reglas no lo permiten, no se guarda nada
            if (actual.IdRol != solicitud.IdRol)
            {
                var rol = await _api.PostAsync<object>("api/Rol/Asignar", new { idCuenta = solicitud.Id, idRol = solicitud.IdRol });
                if (!rol.EsOk) return Json(rol);
            }

            return Json(await _api.PutAsync<object>($"api/GestionUsuario/{solicitud.Id}", new
            {
                TipoDocumento = solicitud.TipoDocumento ?? "",
                Identificacion = solicitud.Identificacion ?? "",
                Nombre = solicitud.Nombre ?? "",
                Correo = solicitud.Correo ?? ""
            }));
        }

        // ingenieros activos que pueden recibir las visitas de otro
        [HttpGet]
        public async Task<IActionResult> Ingenieros()
            => Json(await _api.GetAsync<List<IngenieroActivoApi>>("api/Asignacion/Ingenieros"));

        // pasa todas las visitas activas de un ingeniero a otro; cada una queda en la bitácora
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReasignarVisitas([FromBody] SolicitudReasignarVisitas solicitud)
        {
            var activas = await _api.GetAsync<List<AsignacionActivaApi>>("api/Asignacion/Activas");
            if (!activas.EsOk) return Json(ApiRespuesta<object>.Error(activas.Message));

            var visitas = activas.Data!.Where(a => a.IdCuentaIngeniero == solicitud.IdIngeniero).ToList();
            if (visitas.Count == 0) return Json(ApiRespuesta<object>.Error("El ingeniero ya no tiene visitas activas."));

            var movidas = 0;
            foreach (var visita in visitas)
            {
                var respuesta = await _api.PostAsync<object>($"api/Asignacion/{visita.Id}/Reasignar",
                    new { idCuentaIngenieroNuevo = solicitud.IdIngenieroNuevo, motivo = solicitud.Motivo });
                if (!respuesta.EsOk)
                    return Json(ApiRespuesta<object>.Error($"Se reasignaron {movidas} de {visitas.Count} visitas. {respuesta.Message}"));
                movidas++;
            }
            return Json(new ApiRespuesta<object> { Result = "ok", Message = $"Visitas reasignadas: {movidas}. El nuevo ingeniero debe aceptarlas." });
        }

        // qué puede hacer cada rol (solo consulta: los permisos los valida el API)
        [HttpGet]
        public async Task<IActionResult> RolesPermisos()
        {
            var roles = await _api.GetAsync<List<RolDetalleApi>>("api/Rol");
            var permisos = await _api.GetAsync<List<PermisoRolApi>>("api/Rol/Permisos");
            if (!roles.EsOk || !permisos.EsOk)
                ViewBag.Error = roles.EsOk ? permisos.Message : roles.Message;
            return View(new RolesPermisosViewModel(roles.Data ?? new(), permisos.Data ?? new()));
        }
    }
}
