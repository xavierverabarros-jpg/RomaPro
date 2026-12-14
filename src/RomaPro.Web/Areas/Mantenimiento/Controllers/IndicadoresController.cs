using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Mantenimiento.Controllers;

[Area("Mantenimiento")]
public class IndicadoresController(
    IIndicadoresService indicadores,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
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

    [HasPermission(MantenimientoPermissions.Exportar)]
    public async Task<IActionResult> ExportarCostos(DateTime? desde, DateTime? hasta)
    {
        var hoy = DateTime.Today;
        var desdeReal = desde ?? new DateTime(hoy.Year, hoy.Month, 1);
        var hastaReal = hasta ?? hoy;
        var bytes = await export.CostosActivoExcelAsync(desdeReal, hastaReal);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"costos-activo-{desdeReal:yyyyMMdd}-{hastaReal:yyyyMMdd}.xlsx");
    }
}
