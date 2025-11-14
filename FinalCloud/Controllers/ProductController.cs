using Microsoft.AspNetCore.Mvc;

namespace FinalCloud.Controllers
{
    public class ProductController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
