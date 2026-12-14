using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Inventarios.Controllers;

/// <summary>
/// Conteos físicos: abrir (snapshot), contar por línea, cerrar con ajustes
/// automáticos (permiso ConteoCerrar) y anular. Idempotente por diseño.
/// </summary>
[Area("Inventarios")]
public class ConteosController(
    IConteoFisicoService conteos,
    IBodegaService bodegas) : Controller
{
    [HasPermission(InventariosPermissions.ConteoVer)]
    public async Task<IActionResult> Index(string? estado, int pagina = 1)
    {
        var resultado = await conteos.BuscarAsync(pagina, 20, estado);
        ViewBag.EstadoFiltro = estado;
        ViewBag.Estados = new SelectList(new[]
        {
            new { Id = "Abierto", Nombre = "Abiertos" },
            new { Id = "Cerrado", Nombre = "Cerrados" },
            new { Id = "Anulado", Nombre = "Anulados" }
        }, "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(InventariosPermissions.ConteoVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var conteo = await conteos.ObtenerAsync(id);
        if (conteo is null) return NotFound();
        return View(conteo);
    }

    [HasPermission(InventariosPermissions.ConteoVer)]
    [HttpGet]
    public async Task<IActionResult> Abrir()
    {
        var lista = await bodegas.BuscarAsync(1, 100);
        ViewBag.Bodegas = new SelectList(lista.Items, "Id", "Nombre");
        return View();
    }

    [HasPermission(InventariosPermissions.ConteoVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Abrir(ConteoAbrirInput input)
    {
        var resultado = await conteos.AbrirAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            var lista = await bodegas.BuscarAsync(1, 100);
            ViewBag.Bodegas = new SelectList(lista.Items, "Id", "Nombre");
            return View(input);
        }
        TempData["Ok"] = $"Conteo {resultado.Valor!.Codigo} abierto ({resultado.Valor.TotalLineas} artículo(s) cargados con el stock del sistema).";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(InventariosPermissions.ConteoVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contar(Guid id, Guid lineaId, decimal cantidadFisica, string? observaciones)
    {
        var resultado = await conteos.ContarAsync(id, lineaId,
            new ConteoContarInput(cantidadFisica, observaciones), User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Conteo registrado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(InventariosPermissions.ConteoCerrar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cerrar(Guid id)
    {
        var resultado = await conteos.CerrarAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Conteo cerrado: los ajustes por diferencia fueron generados en el kardex." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(InventariosPermissions.ConteoVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id, string motivo)
    {
        var resultado = await conteos.AnularAsync(id, motivo, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Conteo anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }
}
