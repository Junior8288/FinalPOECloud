using Microsoft.AspNetCore.Mvc;

namespace FinalCloud.Controllers
{
    public class OrderController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
