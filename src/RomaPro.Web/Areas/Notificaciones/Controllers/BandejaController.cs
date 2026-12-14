using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Notificaciones;
using RomaPro.Application.Modules.Notificaciones.Dtos;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Notificaciones.Controllers;

/// <summary>
/// Bandeja personal del usuario. IDOR: todas las acciones usan el usuario
/// autenticado; nunca aceptan usuarioId por parámetro.
/// </summary>
[Area("Notificaciones")]
public class BandejaController(INotificacionService notificaciones) : Controller
{
    [HasPermission(NotificacionesPermissions.BandejaVer)]
    public async Task<IActionResult> Index(string? texto, string? tipo, bool? leida, int pagina = 1)
    {
        var resultado = await notificaciones.MiBandejaAsync(
            User.Identity?.Name is null ? "" : GetUsuarioId(), new NotificacionFiltro(texto, tipo, leida), pagina, 20);
        ViewBag.Filtro = (texto, tipo, leida);
        ViewBag.Tipos = new[] { "Informativa", "Aprobacion", "Rechazo", "Alerta" };
        return View(resultado);
    }

    [HasPermission(NotificacionesPermissions.BandejaVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarLeida(Guid id)
    {
        var resultado = await notificaciones.MarcarLeidaAsync(id, GetUsuarioId());
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Notificación marcada como leída." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(NotificacionesPermissions.BandejaVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarTodasLeidas()
    {
        var resultado = await notificaciones.MarcarTodasLeidasAsync(GetUsuarioId());
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Todas las notificaciones fueron marcadas como leídas." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(NotificacionesPermissions.BandejaVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var resultado = await notificaciones.EliminarAsync(id, GetUsuarioId());
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Notificación eliminada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>El ClaimTypes.NameIdentifier es el UsuarioId real (no el nombre).</summary>
    private string GetUsuarioId() =>
        HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
}
