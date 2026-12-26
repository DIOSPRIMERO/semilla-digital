using FE_PSA.Web.Models;
using FE_PSA.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Security.Claims;

namespace WEB_UI.Controllers
{
    public class AccountController : Controller
    {
        private const string MensajeSinConexion = "No se pudo conectar con el servidor. Intente de nuevo.";

        private readonly IHttpClientFactory _httpClientFactory;

        public AccountController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe, string? returnUrl = null)
        {
            ViewBag.Email = email;
            ViewBag.ReturnUrl = returnUrl;

            try
            {
                var client = _httpClientFactory.CreateClient("Api");
                var response = await client.PostAsJsonAsync("api/Usuario/login", new { email, password });

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.TooManyRequests)
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiError>();
                    ViewBag.Error = error?.Message ?? "Credenciales inválidas";
                    return View();
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.Error = MensajeSinConexion;
                    return View();
                }

                var usuario = await response.Content.ReadFromJsonAsync<LoginRespuesta>();
                var rol = RolSistema.ObtenerNombre(usuario?.RolId ?? 0);

                if (usuario == null || string.IsNullOrEmpty(rol))
                {
                    ViewBag.Error = "La cuenta no tiene un rol válido.";
                    return View();
                }

                await IniciarSesionAsync(usuario, rol, rememberMe);
            }
            catch (HttpRequestException)
            {
                ViewBag.Error = MensajeSinConexion;
                return View();
            }
            catch (TaskCanceledException)
            {
                ViewBag.Error = MensajeSinConexion;
                return View();
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Dashboard");
        }

        private async Task IniciarSesionAsync(LoginRespuesta usuario, string rol, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Name, usuario.Nombre),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, rol),
                new Claim(RolApiHandler.ClaimToken, usuario.Token)
            };

            var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var propiedades = new AuthenticationProperties { IsPersistent = rememberMe };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identidad),
                propiedades);
        }
        // GET: /Account/Registro
        [HttpGet]
        public IActionResult Registro()
        {
            return View();
        }

        // GET: /Account/VerificarCuenta
        [HttpGet]
        public IActionResult VerificarCuenta()
        {
            return View();
        }

        // GET: /Account/OlvidarContrasenia
        [HttpGet]
        public IActionResult OlvidarContrasenia()
        {
            return View();
        }

        // GET: /Account/ValidarToken
        [HttpGet]
        public IActionResult ValidarToken()
        {
            return View();
        }

        // GET: /Account/Perfil
        [Authorize]
        [HttpGet]
        public IActionResult Perfil()
        {
            var rol = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

            ViewBag.NombreUsuario = User.Identity?.Name;
            ViewBag.CorreoUsuario = User.FindFirstValue(ClaimTypes.Email);
            ViewBag.RolUsuario = RolSistema.ObtenerEtiqueta(rol);
            ViewBag.EstaActivo = true;

            return View();
        }

        // GET: /Account/AccesoDenegado
        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        // POST: /Account/Logout
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            {
                try
                {
                    var client = _httpClientFactory.CreateClient("Api");
                    await client.PostAsJsonAsync("api/Usuario/logout", new { usuarioId });
                }
                catch (HttpRequestException)
                {
                    // la sesión local se cierra de todos modos
                }
                catch (TaskCanceledException)
                {
                    // la sesión local se cierra de todos modos
                }
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }
    }
}