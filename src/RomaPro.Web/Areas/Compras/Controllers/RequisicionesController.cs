using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

[Area("Compras")]
public class RequisicionesController(
    IRequisicionService requisiciones,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(ComprasPermissions.RequisicionVer)]
    public async Task<IActionResult> Index(string? texto, Guid? asociadoId, EstadoRequisicion? estado, int pagina = 1)
    {
        var resultado = await requisiciones.BuscarAsync(new RequisicionFiltro(texto, asociadoId, estado, null), pagina, 20);
        ViewBag.Filtro = (texto, asociadoId, estado);
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoRequisicion>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(ComprasPermissions.RequisicionVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var requisicion = await requisiciones.ObtenerAsync(id);
        if (requisicion is null) return NotFound();
        return View(requisicion);
    }

    /// <summary>Descarga del adjunto con permiso server-side (anti-IDOR de archivos).</summary>
    [HasPermission(ComprasPermissions.RequisicionVer)]
    public async Task<IActionResult> DescargarAdjunto(Guid id)
    {
        var adjunto = await requisiciones.DescargarAdjuntoAsync(id);
        if (adjunto is null) return NotFound();
        var (contenido, contentType, nombre) = adjunto.Value;
        return File(contenido, contentType, nombre);
    }

    [HasPermission(ComprasPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, Guid? asociadoId, EstadoRequisicion? estado)
    {
        var bytes = await export.RequisicionesExcelAsync(new RequisicionFiltro(texto, asociadoId, estado, null));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"requisiciones-{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
