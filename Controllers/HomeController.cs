using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AquantaWeb.Models;

namespace AquantaWeb.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AquantaWeb.Services.EntropyAnalyzerService _entropyService;

    public HomeController(ILogger<HomeController> logger, AquantaWeb.Services.EntropyAnalyzerService entropyService)
    {
        _logger = logger;
        _entropyService = entropyService;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Hakkimizda()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Dashboard()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("IsLoggedIn")))
        {
            return RedirectToAction("GirisYap", "Auth");
        }

        var nodes = _entropyService.GetAllNodes();
        return View(nodes);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Skorbord()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("IsLoggedIn")))
        {
            return RedirectToAction("GirisYap", "Auth");
        }

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Analizler()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("IsLoggedIn")))
        {
            return RedirectToAction("GirisYap", "Auth");
        }

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Kayitlar()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("IsLoggedIn")))
        {
            return RedirectToAction("GirisYap", "Auth");
        }

        return View();
    }

    [HttpGet]
    public IActionResult GetLiveNodeData(string nodeId)
    {
        var data = _entropyService.GetLiveNodeData(nodeId);
        return Json(data);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
