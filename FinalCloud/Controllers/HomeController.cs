using System.Diagnostics;
using FinalCloud.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinalCloud.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

   

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        public IActionResult Index()
        {
            
            var user = HttpContext.Session.GetString("LoggedUser");

            if (user == null)
            {
                return RedirectToAction("Login", "Login");
            }

            return View();
        }


    }
}
