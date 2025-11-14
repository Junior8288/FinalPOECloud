using Microsoft.AspNetCore.Mvc;

namespace AndAgain.Controllers
{
    public class CustomerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
