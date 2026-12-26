using System.Diagnostics;
using FE_PSA.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    public class HomeController : Controller
    {
        // Landing Page Semilla Digital
        public IActionResult Index()
        {
            return View();
        }

        // La sección de contacto se retiró: la ruta antigua redirige al inicio.
        public IActionResult Contacto()
        {
            return RedirectToActionPermanent("Index");
        }

        // dirección que no existe u otra respuesta sin contenido (UseStatusCodePagesWithReExecute en Program.cs)
        public IActionResult Estado(int id)
        {
            return View(id);
        }

        // página de error fuera de desarrollo (UseExceptionHandler en Program.cs)
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
