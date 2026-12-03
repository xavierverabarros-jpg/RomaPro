using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Mantenimiento.Controllers;

[Area("Mantenimiento")]
public class IndicadoresController(IIndicadoresService indicadores) : Controller
{
    [HasPermission(MantenimientoPermissions.IndicadoresVer)]
    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta)
    {
        // Defaults: mes corriente
        var hoy = DateTime.Today;
        ViewBag.Desde = desde ?? new DateTime(hoy.Year, hoy.Month, 1);
        ViewBag.Hasta = hasta ?? hoy;
        var desdeReal = ViewBag.Desde as DateTime? ?? hoy;
        var hastaReal = ViewBag.Hasta as DateTime? ?? hoy;

        ViewBag.Resumen = await indicadores.ResumenAsync(desdeReal, hastaReal);
        ViewBag.Costos = await indicadores.CostosPorActivoAsync(desdeReal, hastaReal);
        return View();
    }
}
