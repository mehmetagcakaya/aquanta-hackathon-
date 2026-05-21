using Microsoft.AspNetCore.Mvc;

namespace AquantaWeb.Controllers;

public class AuthController : Controller
{
    public IActionResult KayitOl()
    {
        return View();
    }

    public IActionResult GirisYap()
    {
        // View henüz mevcut değilse boş dönebilir veya Index'e yönlendirebilir.
        // Ancak kullanıcıdan talep geldiği için View'ı arayacaktır.
        return View();
    }

    [HttpPost]
    public IActionResult KayitOl(string adSoyad, string email, string ilce, string mahalle, string sifre)
    {
        // Kayıt işlemleri burada yapılacak.
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public IActionResult GirisYap(string email, string sifre)
    {
        // Giriş işlemleri burada yapılacak.
        return RedirectToAction("Index", "Home");
    }
    [HttpPost]
    public IActionResult SetLoginSession(string uid)
    {
        if (string.IsNullOrEmpty(uid)) return BadRequest("UID cannot be empty.");
        
        HttpContext.Session.SetString("IsLoggedIn", "true");
        HttpContext.Session.SetString("UserUid", uid);
        return Ok();
    }

    [HttpPost]
    public IActionResult ClearSession()
    {
        HttpContext.Session.Clear();
        return Ok();
    }
}
