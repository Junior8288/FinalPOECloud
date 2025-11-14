
using Microsoft.AspNetCore.Mvc;

namespace FinalCloud.Controllers
{
    public class CustomerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
