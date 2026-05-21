using Microsoft.AspNetCore.Mvc;

namespace AquantaWeb.Controllers
{
    public class UserController : Controller
    {
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Profil()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("IsLoggedIn")))
            {
                return RedirectToAction("GirisYap", "Auth");
            }

            return View();
        }
    }
}
