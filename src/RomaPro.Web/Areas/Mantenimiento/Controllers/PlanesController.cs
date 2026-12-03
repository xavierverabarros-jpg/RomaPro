using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Mantenimiento.Controllers;

[Area("Mantenimiento")]
public class PlanesController(
    IPlanPreventivoService planes,
    IActivoService activos) : Controller
{
    [HasPermission(MantenimientoPermissions.PlanVer)]
    public async Task<IActionResult> Index(bool? vigente, int pagina = 1)
    {
        var resultado = await planes.BuscarAsync(pagina, 20, vigente);
        ViewBag.VigenteFiltro = vigente;
        ViewBag.Vigentes = new SelectList(
            new List<object>
            {
                new { Id = true, Nombre = "Vigentes" },
                new { Id = false, Nombre = "Pausados" }
            }, "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(MantenimientoPermissions.PlanEditar)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarSelectoresAsync();
        return View();
    }

    [HasPermission(MantenimientoPermissions.PlanEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(PlanInput input)
    {
        var resultado = await planes.CrearAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            return View(input);
        }
        TempData["Ok"] = $"Plan {resultado.Valor!.Nombre} creado.";
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(MantenimientoPermissions.PlanEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var plan = await planes.ObtenerAsync(id);
        if (plan is null) return NotFound();
        await CargarSelectoresAsync();
        ViewBag.PlanId = id;
        return View(new PlanInput(plan.Nombre, plan.ActivoId,
            Enum.Parse<FrecuenciaPlan>(plan.FrecuenciaTipo), plan.FrecuenciaValor,
            plan.TituloPlantilla, plan.DescripcionTrabajo,
            Enum.Parse<PrioridadOrden>(plan.PrioridadDefault), plan.ProximaGeneracion));
    }

    [HasPermission(MantenimientoPermissions.PlanEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, PlanInput input)
    {
        var resultado = await planes.EditarAsync(id, input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            ViewBag.PlanId = id;
            return View(input);
        }
        TempData["Ok"] = "Plan actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(MantenimientoPermissions.PlanAnular)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id)
    {
        var resultado = await planes.AnularAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Plan anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(MantenimientoPermissions.PlanEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarVigencia(Guid id, bool vigente)
    {
        var resultado = await planes.CambiarVigenciaAsync(id, vigente, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? (vigente ? "Plan reanudado." : "Plan pausado.") : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(MantenimientoPermissions.PlanEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerarVencidas()
    {
        var resultado = await planes.GenerarOrdenesVencidasAsync(User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? $"{resultado.Valor} orden(es) de trabajo preventiva(s) generadas." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarSelectoresAsync()
    {
        var activosList = await activos.BuscarAsync(
            new ActivoFiltro(null, null, null, null, true), 1, 500);
        ViewBag.Activos = new SelectList(activosList.Items, "Id", "Nombre");
        ViewBag.Frecuencias = new SelectList(
            Enum.GetValues<FrecuenciaPlan>().Select(f => new { Id = (int)f, Nombre = f.ToString() }),
            "Id", "Nombre");
        ViewBag.Prioridades = new SelectList(
            Enum.GetValues<PrioridadOrden>().Select(p => new { Id = (int)p, Nombre = p.ToString() }),
            "Id", "Nombre");
    }
}
