using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Asociados;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Asociados.Controllers;

[Area("Asociados")]
public class HomologacionController(
    IHomologacionService homologacion,
    IAsociadoService asociados) : Controller
{
    [HasPermission(AsociadosPermissions.HomologacionEjecutar)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var h = await homologacion.ObtenerAsync(id);
        if (h is null) return NotFound();
        return View(h);
    }

    [HasPermission(AsociadosPermissions.HomologacionEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarItem(Guid homologacionId, Guid itemId, Guid asociadoId,
        bool cumplido, Guid? documentoAsociadoId, string? observaciones)
    {
        var resultado = await homologacion.MarcarItemAsync(homologacionId, itemId, cumplido, documentoAsociadoId, observaciones);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? null : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id = homologacionId });
    }

    [HasPermission(AsociadosPermissions.HomologacionEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(Guid homologacionId, Guid asociadoId)
    {
        var resultado = await homologacion.AprobarAsync(homologacionId);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Homologación aprobada: asociado activo." : resultado.Error;
        return resultado.Exito
            ? RedirectToAction(nameof(AsociadosController.Detalle), "Asociados", new { id = asociadoId })
            : RedirectToAction(nameof(Detalle), new { id = homologacionId });
    }

    [HasPermission(AsociadosPermissions.HomologacionEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(Guid homologacionId, Guid asociadoId, string? observaciones)
    {
        var resultado = await homologacion.RechazarAsync(homologacionId, observaciones);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Homologación rechazada." : resultado.Error;
        return RedirectToAction(nameof(AsociadosController.Detalle), "Asociados", new { id = asociadoId });
    }

    [HasPermission(AsociadosPermissions.HomologacionEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desechar(Guid homologacionId, Guid asociadoId)
    {
        var resultado = await homologacion.DesecharAsync(homologacionId);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Homologación desechada; asociado de vuelta a Potencial." : resultado.Error;
        return RedirectToAction(nameof(AsociadosController.Detalle), "Asociados", new { id = asociadoId });
    }
}
