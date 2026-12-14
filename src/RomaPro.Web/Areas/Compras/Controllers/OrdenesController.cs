using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

[Area("Compras")]
public class OrdenesController(
    IOrdenCompraService ordenes,
    IComprasSelectorService selector,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(ComprasPermissions.OrdenVer)]
    public async Task<IActionResult> Index(string? texto, Guid? asociadoId, EstadoOrdenCompra? estado, int pagina = 1)
    {
        var resultado = await ordenes.BuscarAsync(new OrdenFiltro(texto, asociadoId, estado), pagina, 20);
        ViewBag.Filtro = (texto, asociadoId, estado);
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoOrdenCompra>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(ComprasPermissions.OrdenVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var orden = await ordenes.ObtenerAsync(id);
        if (orden is null) return NotFound();
        return View(orden);
    }

    [HasPermission(ComprasPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, Guid? asociadoId, EstadoOrdenCompra? estado)
    {
        var bytes = await export.OrdenesCompraExcelAsync(new OrdenFiltro(texto, asociadoId, estado));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ordenes-compra-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HasPermission(ComprasPermissions.OrdenCrear)]
    [HttpGet]
    public async Task<IActionResult> Emitir()
    {
        await CargarSelectoresAsync();
        return View();
    }

    [HasPermission(ComprasPermissions.OrdenCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Emitir(OrdenCompraInput input)
    {
        var resultado = await ordenes.EmitirAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            return View(input);
        }
        TempData["Ok"] = $"Orden {resultado.Valor!.Codigo} emitida.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(ComprasPermissions.OrdenEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarEnviada(Guid id)
    {
        var resultado = await ordenes.MarcarEnviadaAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Orden marcada como enviada." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(ComprasPermissions.OrdenEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarRecibida(Guid id, bool parcial = false)
    {
        var resultado = await ordenes.MarcarRecibidaAsync(id, parcial, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? (parcial ? "Recepción parcial registrada." : "Orden marcada como recibida.") : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(ComprasPermissions.OrdenEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id, string motivo)
    {
        var resultado = await ordenes.AnularAsync(id, motivo ?? "", User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Orden anulada." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task CargarSelectoresAsync()
    {
        ViewBag.RequisicionesAprobadas = await selector.RequisicionesAprobadasSinOrdenAsync();
        ViewBag.Proveedores = await selector.ProveedoresActivosAsync();
        ViewBag.Config = await selector.ObtenerConfiguracionAsync();
    }
}
