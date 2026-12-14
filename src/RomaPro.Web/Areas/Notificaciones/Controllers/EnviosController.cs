using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Notificaciones;
using RomaPro.Application.Modules.Notificaciones.Dtos;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Notificaciones.Controllers;

/// <summary>
/// Bitácora de envíos de email (administración). Reencolado individual y masivo
/// de fallos. El estado del SMTP se muestra para diagnosticar el "modo bandeja interna".
/// </summary>
[Area("Notificaciones")]
public class EnviosController(IEnvioEmailService envios) : Controller
{
    [HasPermission(NotificacionesPermissions.EnviosVer)]
    public async Task<IActionResult> Index(string? texto, string? estado, int pagina = 1)
    {
        var resultado = await envios.BuscarAsync(new EnvioEmailFiltro(texto, estado), pagina, 20);
        ViewBag.Filtro = (texto, estado);
        ViewBag.Resumen = await envios.ResumenAsync();
        ViewBag.Estados = new[] { "EnColado", "Enviado", "Fallido", "Abandonado" };
        return View(resultado);
    }

    [HasPermission(NotificacionesPermissions.EnviosVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reencolar(Guid id)
    {
        var resultado = await envios.ReencolarAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Envío reencolado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(NotificacionesPermissions.EnviosVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReencolarTodos()
    {
        var resultado = await envios.ReencolarTodosAsync();
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? $"{resultado.Valor} envío(s) reencolado(s)." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }
}
