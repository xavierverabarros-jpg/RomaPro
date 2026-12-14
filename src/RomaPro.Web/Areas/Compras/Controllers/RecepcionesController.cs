using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Compras;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Compras.Controllers;

/// <summary>
/// Recepciones detalladas de OC: pantalla por orden con pendientes, registro de la
/// entrega (cantidades parciales) y estado de la OC. Los ingresos a Inventarios se
/// generan al completar el total pedido (flujo idempotente existente).
/// </summary>
[Area("Compras")]
public class RecepcionesController(
    IRecepcionService recepciones,
    IOrdenCompraService ordenes,
    IBodegaService bodegas) : Controller
{
    [HasPermission(ComprasPermissions.RecepcionVer)]
    public async Task<IActionResult> Index(int pagina = 1)
    {
        // Órdenes Enviadas/RecibidaParcial son las recepcionables; Recibidas muestran su historial
        var enviadas = await ordenes.PorEstadoAsync(Domain.Entities.Compras.EstadoOrdenCompra.Enviada);
        var parciales = await ordenes.PorEstadoAsync(Domain.Entities.Compras.EstadoOrdenCompra.RecibidaParcial);
        ViewBag.Recepcionables = enviadas.Concat(parciales).OrderBy(o => o.FechaOrden).ToList();
        return View();
    }

    [HasPermission(ComprasPermissions.RecepcionVer)]
    public async Task<IActionResult> PorOrden(Guid id)
    {
        var orden = await ordenes.ObtenerAsync(id);
        if (orden is null) return NotFound();

        var pendientes = await recepciones.PendientesAsync(id);
        ViewBag.Orden = orden;
        ViewBag.Pendientes = pendientes.Exito ? pendientes.Valor : [];
        ViewBag.ErrorPendientes = pendientes.Exito ? null : pendientes.Error;
        ViewBag.Historial = await recepciones.PorOrdenAsync(id);
        var listaBodegas = await bodegas.BuscarAsync(1, 100);
        ViewBag.Bodegas = new SelectList(listaBodegas.Items, "Id", "Nombre");
        return View();
    }

    [HasPermission(ComprasPermissions.RecepcionRegistrar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(Guid ordenCompraId, DateTime fechaRecepcion,
        string? documentoProveedor, string? observaciones, Guid? bodegaDestinoId)
    {
        // Cantidades: campos "recib_{itemId}" del formulario (vacío o 0 = no vino en esta entrega)
        var lineas = Request.Form
            .Where(kv => kv.Key.StartsWith("recib_") && !string.IsNullOrWhiteSpace(kv.Value))
            .Select(kv => new RecepcionLineaInput(
                Guid.Parse(kv.Key["recib_".Length..]),
                decimal.TryParse(kv.Value, out var cant) ? cant : 0m,
                null))
            .Where(l => l.CantidadRecibida > 0)
            .ToList();

        var resultado = await recepciones.RegistrarAsync(new RecepcionRegistrarInput(
            ordenCompraId, fechaRecepcion, documentoProveedor, observaciones, bodegaDestinoId, lineas),
            User.Identity?.Name ?? "");

        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? $"Recepción {resultado.Valor!.Codigo} registrada." : resultado.Error;
        return RedirectToAction(nameof(PorOrden), new { id = ordenCompraId });
    }
}
