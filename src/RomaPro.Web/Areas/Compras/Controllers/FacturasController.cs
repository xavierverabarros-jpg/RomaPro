using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

/// <summary>
/// Facturas del proveedor contra OC con conciliación automática. Discrepancias
/// (diferencia > tolerancia 1% del monto OC) requieren aceptación manual con comentario.
/// </summary>
[Area("Compras")]
public class FacturasController(IFacturaService facturas) : Controller
{
    [HasPermission(ComprasPermissions.FacturaVer)]
    public async Task<IActionResult> Index(string? texto, string? estado, int pagina = 1)
    {
        var resultado = await facturas.BuscarAsync(texto, estado, pagina, 20);
        ViewBag.Filtro = (texto, estado);
        ViewBag.Resumen = await facturas.ResumenAsync();
        ViewBag.Estados = new[] { "Registrada", "Conciliada", "EnDiscrepancia", "Anulada" };
        return View(resultado);
    }

    [HasPermission(ComprasPermissions.FacturaVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var factura = await facturas.ObtenerAsync(id);
        if (factura is null) return NotFound();
        return View(factura);
    }

    [HasPermission(ComprasPermissions.FacturaEditar)]
    [HttpGet]
    public async Task<IActionResult> Registrar(Guid? ordenCompraId)
    {
        ViewBag.Ordenes = await ordenesPorEstado();
        ViewBag.OrdenCompraId = ordenCompraId;
        return View();
    }

    [HasPermission(ComprasPermissions.FacturaEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(FacturaRegistrarInput input, IFormFile? archivo)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Ordenes = await ordenesPorEstado();
            return View(input);
        }
        Stream? stream = archivo is { Length: > 0 } ? archivo.OpenReadStream() : null;
        var resultado = await facturas.RegistrarAsync(input, stream, archivo?.FileName, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            ViewBag.Ordenes = await ordenesPorEstado();
            return View(input);
        }
        TempData["Ok"] = resultado.Valor!.Estado == "EnDiscrepancia"
            ? $"Factura {resultado.Valor.Codigo} registrada EN DISCREPANCIA (diferencia {resultado.Valor.Diferencia:N2} fuera de tolerancia)."
            : $"Factura {resultado.Valor.Codigo} registrada y conciliada automáticamente.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(ComprasPermissions.FacturaEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AceptarDiscrepancia(Guid id, string comentario)
    {
        var resultado = await facturas.AceptarDiscrepanciaAsync(id, comentario, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Discrepancia aceptada: factura conciliada con comentario." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(ComprasPermissions.FacturaEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recalcular(Guid id)
    {
        var resultado = await facturas.RecalcularConciliacionAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Conciliación recalculada con los datos actuales." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(ComprasPermissions.FacturaEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id, string motivo)
    {
        var resultado = await facturas.AnularAsync(id, motivo, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Factura anulada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(ComprasPermissions.FacturaVer)]
    [HttpGet]
    public async Task<IActionResult> DescargarAdjunto(Guid id)
    {
        var adjunto = await facturas.DescargarAdjuntoAsync(id);
        if (adjunto is null) return NotFound();
        return File(adjunto.Value.Contenido, adjunto.Value.ContentType, adjunto.Value.NombreArchivo);
    }

    private async Task<SelectList> ordenesPorEstado()
    {
        // Facturables: OC recibidas (completas o parciales) — el proveedor ya entregó
        var recibidas = await facturasRecibibles();
        return new SelectList(recibidas.Select(o => new { o.Id, Nombre = $"{o.Codigo} — {o.ProveedorNombre} ({o.MontoTotal:N2})" }),
            "Id", "Nombre");
    }

    private async Task<List<RomaPro.Application.Modules.Compras.Dtos.OrdenCompraDto>> facturasRecibibles()
    {
        // Usamos el servicio de facturas para obtener OC vía resumen; el listado de OC
        // facturables viene de Ordenes por estado (Recibida + RecibidaParcial)
        var ordenesSvc = HttpContext.RequestServices.GetRequiredService<IOrdenCompraService>();
        var recibidas = await ordenesSvc.PorEstadoAsync(Domain.Entities.Compras.EstadoOrdenCompra.Recibida);
        var parciales = await ordenesSvc.PorEstadoAsync(Domain.Entities.Compras.EstadoOrdenCompra.RecibidaParcial);
        return recibidas.Concat(parciales).OrderBy(o => o.FechaOrden).ToList();
    }
}
