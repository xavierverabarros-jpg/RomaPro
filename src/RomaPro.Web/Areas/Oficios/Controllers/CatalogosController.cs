using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Oficios;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Oficios.Controllers;

/// <summary>Administración de series de numeración y tipos de oficio.</summary>
[Area("Oficios")]
public class CatalogosController(IOficiosCatalogoService catalogos) : Controller
{
    [HasPermission(OficiosPermissions.SerieEditar)]
    public async Task<IActionResult> Index()
    {
        ViewBag.Series = await catalogos.SeriesAsync();
        ViewBag.Tipos = await catalogos.TiposAsync();
        return View();
    }

    [HasPermission(OficiosPermissions.SerieEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearSerie(string nombre, string prefijo)
    {
        var resultado = await catalogos.CrearSerieAsync(nombre, prefijo, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? $"Serie {resultado.Valor!.Prefijo} creada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(OficiosPermissions.SerieEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarSerie(int id, string nombre, string prefijo)
    {
        var resultado = await catalogos.EditarSerieAsync(id, nombre, prefijo, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Serie actualizada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(OficiosPermissions.TipoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearTipo(string nombre)
    {
        var resultado = await catalogos.CrearTipoAsync(nombre, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? $"Tipo {resultado.Valor!.Nombre} creado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(OficiosPermissions.TipoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(bool esSerie, int id)
    {
        var resultado = await catalogos.AnularCatalogoAsync(esSerie, id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Registro anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }
}
