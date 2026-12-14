using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Inventarios.Controllers;

[Area("Inventarios")]
public class KardexController(
    IKardexService kardex,
    IArticuloService articulos,
    IBodegaService bodegas,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(InventariosPermissions.KardexVer)]
    public async Task<IActionResult> Index(Guid articuloId, Guid? bodegaId, DateTime? desde, DateTime? hasta, int pagina = 1)
    {
        var resultado = await kardex.KardexArticuloAsync(articuloId, bodegaId, desde, hasta, pagina, 30);
        ViewBag.ArticuloId = articuloId;
        ViewBag.BodegaId = bodegaId;
        ViewBag.Desde = desde;
        ViewBag.Hasta = hasta;
        ViewBag.Articulos = new SelectList(
            await articulos.BuscarAsync(new ArticuloFiltro(null, null, null), 1, 500).ContinueWith(t => t.Result.Items),
            "Id", "Nombre");
        ViewBag.Bodegas = new SelectList(
            await bodegas.BuscarAsync(1, 100).ContinueWith(t => t.Result.Items), "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(InventariosPermissions.KardexVer)]
    public async Task<IActionResult> Stock(Guid? bodegaId)
    {
        var resultado = await kardex.StockPorBodegaAsync(bodegaId, 1, 500);
        ViewBag.BodegaId = bodegaId;
        ViewBag.Bodegas = new SelectList(
            await bodegas.BuscarAsync(1, 100).ContinueWith(t => t.Result.Items), "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(InventariosPermissions.Exportar)]
    public async Task<IActionResult> ExportarStock(Guid? bodegaId)
    {
        var bytes = await export.StockExcelAsync(bodegaId);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"stock-{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
