using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

[Area("Compras")]
public class RequisicionesController(IRequisicionService requisiciones) : Controller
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
    public async Task<IActionResult> ExportarExcel()
    {
        var resultado = await requisiciones.BuscarAsync(new RequisicionFiltro(null, null, null, null), 1, 5000);
        // Excel simple con ClosedXML sería parte de ExportService; por ahora devolvemos CSV
        var sb = new System.Text.StringBuilder("Codigo,Area,Solicitante,Monto,Estado,FechaRequerida\n");
        foreach (var r in resultado.Items)
            sb.AppendLine($"\"{r.Codigo}\",\"{r.Area}\",\"{r.SolicitantePor}\",{r.MontoTotal},{r.Estado},{r.FechaRequerida:yyyy-MM-dd}");
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"requisiciones-{DateTime.Now:yyyyMMdd}.csv");
    }
}
