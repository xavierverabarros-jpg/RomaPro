using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RomaPro.Web.Authorization;
using RomaPro.Web.Models;

namespace RomaPro.Web.Controllers;

[HasPermission(RomaPro.Application.Modules.Core.CorePermissions.Acceder)]
public class HomeController : Controller
{
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? codigo)
    {
        if (codigo.HasValue)
        {
            HttpContext.Response.StatusCode = codigo.Value;
            ViewData["Title"] = codigo == 404 ? "Página no encontrada" : "Error";
        }
        return View("Error", new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
