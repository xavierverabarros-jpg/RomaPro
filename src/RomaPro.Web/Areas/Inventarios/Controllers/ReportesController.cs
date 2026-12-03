using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Inventarios.Controllers;

[Area("Inventarios")]
public class ReportesController(
    IKardexService kardex,
    IMovimientoInventarioService movimientos,
    IArticuloService articulos,
    IBodegaService bodegas) : Controller
{
    [HasPermission(InventariosPermissions.MovimientoVer)]
    public async Task<IActionResult> Index(Guid? bodegaId)
    {
        ViewBag.Stock = await kardex.StockPorBodegaAsync(bodegaId, 1, 500);
        ViewBag.BodegaId = bodegaId;
        ViewBag.Bodegas = new SelectList(
            await bodegas.BuscarAsync(1, 100).ContinueWith(t => t.Result.Items), "Id", "Nombre");
        return View();
    }
}
