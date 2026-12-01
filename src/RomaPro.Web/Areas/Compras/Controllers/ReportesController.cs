using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

[Area("Compras")]
public class ReportesController(
    IOrdenCompraService ordenes,
    IRequisicionService requisiciones) : Controller
{
    [HasPermission(ComprasPermissions.OrdenVer)]
    public async Task<IActionResult> Index(EstadoOrdenCompra? estado)
    {
        ViewBag.Resumen = await ordenes.ResumenPorEstadoAsync();
        ViewBag.Ordenes = await ordenes.PorEstadoAsync(estado);
        ViewBag.EstadoFiltro = estado;
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoOrdenCompra>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View();
    }
}
