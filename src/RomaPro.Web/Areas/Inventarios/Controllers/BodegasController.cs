using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Inventarios.Controllers;

[Area("Inventarios")]
public class BodegasController(IBodegaService bodegas) : Controller
{
    [HasPermission(InventariosPermissions.BodegaVer)]
    public async Task<IActionResult> Index(int pagina = 1)
    {
        return View(await bodegas.BuscarAsync(pagina, 20));
    }

    [HasPermission(InventariosPermissions.BodegaVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var bodega = await bodegas.ObtenerAsync(id);
        if (bodega is null) return NotFound();
        return View(bodega);
    }

    [HasPermission(InventariosPermissions.BodegaEditar)]
    [HttpGet]
    public IActionResult Crear()
    {
        return View(new BodegaInput("", "", [new BodegaUbicacionInput("", null, null, null, null)]));
    }

    [HasPermission(InventariosPermissions.BodegaEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(BodegaInput input)
    {
        var resultado = await bodegas.CrearAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            return View(input);
        }
        TempData["Ok"] = $"Bodega {resultado.Valor!.Nombre} creada.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(InventariosPermissions.BodegaEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var bodega = await bodegas.ObtenerAsync(id);
        if (bodega is null) return NotFound();
        ViewBag.BodegaId = id;
        return View(new BodegaInput(bodega.Nombre, bodega.Direccion,
            bodega.Ubicaciones.Select(u => new BodegaUbicacionInput(u.Codigo, u.Pasillo, u.Estante, u.Nivel, u.Descripcion)).ToList()));
    }

    [HasPermission(InventariosPermissions.BodegaEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, BodegaInput input)
    {
        var resultado = await bodegas.EditarAsync(id, input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            ViewBag.BodegaId = id;
            return View(input);
        }
        TempData["Ok"] = "Bodega actualizada.";
        return RedirectToAction(nameof(Detalle), new { id });
    }
}
