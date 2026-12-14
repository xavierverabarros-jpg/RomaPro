using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Notificaciones;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Notificaciones.Controllers;

/// <summary>Panel de alertas operativas consolidadas (filtrado por permisos del módulo origen).</summary>
[Area("Notificaciones")]
public class AlertasController(IAlertasService alertas) : Controller
{
    [HasPermission(NotificacionesPermissions.AlertasVer)]
    public async Task<IActionResult> Index(int dias = 30)
    {
        ViewBag.DiasUsados = dias is < 7 or > 180 ? 30 : dias;
        var usuarioId = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";
        return View(await alertas.ObtenerAlertasAsync(usuarioId, ViewBag.DiasUsados));
    }
}
