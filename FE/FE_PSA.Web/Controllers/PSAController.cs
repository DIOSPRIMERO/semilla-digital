using Microsoft.AspNetCore.Mvc;

namespace WEB_UI.Controllers
{
    public class PSAController : Controller
    {
        // Landing Page Programa PSA
        public IActionResult Index()
        {
            return View();
        }
    }
}