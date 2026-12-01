using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

/// <summary>
/// Cola unida de aprobación multinivel: el servicio arma la cola según los
/// permisos AprobarNivel{1..3} del usuario y valida el nivel server-side al aprobar.
/// </summary>
[Area("Compras")]
public class AprobacionesController(
    IRequisicionService requisiciones,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(ComprasPermissions.RequisicionVer)]
    public async Task<IActionResult> Pendientes()
    {
        var pendientes = await requisiciones.PendientesDeMisNivelesAsync(currentUser.UsuarioId!);
        // Flags para la vista: qué niveles puede aprobar el usuario
        ViewBag.PuedeNivel1 = await currentUser.TienePermisoAsync(ComprasPermissions.AprobarNivel1);
        ViewBag.PuedeNivel2 = await currentUser.TienePermisoAsync(ComprasPermissions.AprobarNivel2);
        ViewBag.PuedeNivel3 = await currentUser.TienePermisoAsync(ComprasPermissions.AprobarNivel3);
        return View(pendientes);
    }

    [HasPermission(ComprasPermissions.RequisicionVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(Guid id)
    {
        var resultado = await requisiciones.AprobarAsync(id, currentUser.UsuarioId!);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Requisición aprobada." : resultado.Error;
        return RedirectToAction(nameof(Pendientes));
    }

    [HasPermission(ComprasPermissions.RequisicionVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(Guid id, string motivo)
    {
        var resultado = await requisiciones.RechazarAsync(id, currentUser.UsuarioId!, motivo ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Requisición rechazada." : resultado.Error;
        return RedirectToAction(nameof(Pendientes));
    }
}
