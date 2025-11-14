using Microsoft.AspNetCore.Mvc;

namespace AndAgain.Controllers
{
    public class OrderController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
