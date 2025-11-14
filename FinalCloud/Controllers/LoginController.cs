using FinalCloud.Models;
using FinalCloud.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace FinalCloud.Controllers
{
    public class LoginController : Controller
    {
        private List<Login> users = new List<Login>
        {
            new Login { Id = 1, Username = "admin", Password = "1234" }
        };

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }


        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            var user = users.FirstOrDefault(x =>
                x.Username == model.Username && x.Password == model.Password);

            if (user != null)
            {
                // Save session in ASP.NET Core
                HttpContext.Session.SetString("User", user.Username);
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Invalid username or password";
            return View(model);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
