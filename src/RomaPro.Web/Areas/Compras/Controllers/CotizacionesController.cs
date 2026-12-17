using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

/// <summary>
/// Cotizaciones por requisición Aprobada: solicitar a proveedores, registrar
/// respuestas con precios, comparativo y adjudicación. La OC ganadora se emite
/// desde Órdenes indicando el proveedor adjudicado.
/// </summary>
[Area("Compras")]
public class CotizacionesController(
    ICotizacionService cotizaciones,
    IComprasSelectorService selector) : Controller
{
    [HasPermission(ComprasPermissions.CotizacionVer)]
    public async Task<IActionResult> Index(int pagina = 1)
    {
        return View(await cotizaciones.RequisicionesAprobadasAsync(pagina, 15));
    }

    /// <summary>Detalle de cotizaciones de una requisición (comparativo incluido).</summary>
    [HasPermission(ComprasPermissions.CotizacionVer)]
    public async Task<IActionResult> PorRequisicion(Guid id)
    {
        var requisicion = await cotizaciones.RequisicionesAprobadasAsync(1, 200);
        var requisicionDto = requisicion.Items.FirstOrDefault(r => r.Id == id);
        if (requisicionDto is null) return NotFound();

        ViewBag.Requisicion = requisicionDto;
        ViewBag.Cotizaciones = await cotizaciones.PorRequisicionAsync(id);
        ViewBag.Comparativo = await cotizaciones.ComparativoAsync(id);
        ViewBag.Proveedores = await ProveedoresSelectAsync();
        return View();
    }

    [HasPermission(ComprasPermissions.CotizacionEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Solicitar(Guid requisicionId, Guid asociadoId, string? observaciones)
    {
        var resultado = await cotizaciones.SolicitarAsync(
            new CotizacionSolicitarInput(requisicionId, asociadoId, observaciones), User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Cotización solicitada." : resultado.Error;
        return RedirectToAction(nameof(PorRequisicion), new { id = requisicionId });
    }

    [HasPermission(ComprasPermissions.CotizacionEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarRespuesta(Guid id, Guid requisicionId,
        int plazoEntregaDias, DateTime? vigenciaHasta, string? observaciones)
    {
        // Precios: campos "precio_{detalleId}" del formulario
        var precios = Request.Form
            .Where(kv => kv.Key.StartsWith("precio_") && !string.IsNullOrWhiteSpace(kv.Value))
            .Select(kv => new CotizacionPrecioInput(
                Guid.Parse(kv.Key["precio_".Length..]), decimal.Parse(kv.Value.ToString())))
            .ToList();

        var resultado = await cotizaciones.RegistrarRespuestaAsync(id,
            new CotizacionRespuestaInput(plazoEntregaDias, vigenciaHasta, observaciones, precios),
            User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Respuesta registrada con precios." : resultado.Error;
        return RedirectToAction(nameof(PorRequisicion), new { id = requisicionId });
    }

    [HasPermission(ComprasPermissions.CotizacionEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjudicar(Guid id, Guid requisicionId)
    {
        var resultado = await cotizaciones.AdjudicarAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Cotización adjudicada (las demás de la requisición quedan desmarcadas)." : resultado.Error;
        return RedirectToAction(nameof(PorRequisicion), new { id = requisicionId });
    }

    [HasPermission(ComprasPermissions.CotizacionEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Descartar(Guid id, Guid requisicionId)
    {
        var resultado = await cotizaciones.DescartarAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Cotización descartada." : resultado.Error;
        return RedirectToAction(nameof(PorRequisicion), new { id = requisicionId });
    }

    [HasPermission(ComprasPermissions.CotizacionEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id, Guid requisicionId)
    {
        var resultado = await cotizaciones.AnularAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Cotización anulada." : resultado.Error;
        return RedirectToAction(nameof(PorRequisicion), new { id = requisicionId });
    }

    private async Task<SelectList> ProveedoresSelectAsync()
    {
        var proveedores = await selector.ProveedoresActivosAsync();
        return new SelectList(proveedores.Select(p => new { p.Id, p.RazonSocial }), "Id", "RazonSocial");
    }
}
