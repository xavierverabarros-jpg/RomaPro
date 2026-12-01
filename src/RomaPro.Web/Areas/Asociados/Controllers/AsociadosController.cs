using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Asociados;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Asociados.Controllers;

[Area("Asociados")]
public class AsociadosController(
    IAsociadoService asociados,
    ICatalogoRepository<TipoAsociado> tipos,
    ICatalogoRepository<TipoDocumento> tiposDocumento,
    IHomologacionService homologacion,
    RomaPro.Infrastructure.Export.IExportService exportService,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(AsociadosPermissions.AsociadoVer)]
    public async Task<IActionResult> Index(string? texto, int? tipoId, EstadoAsociado? estado, int pagina = 1)
    {
        var resultado = await asociados.BuscarAsync(new AsociadoFiltro(texto, tipoId, estado), pagina, 20);
        ViewBag.Filtro = (texto, tipoId, estado);
        ViewBag.Tipos = new SelectList(await tipos.ListarAsync(), "Id", "Nombre");
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoAsociado>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(AsociadosPermissions.AsociadoVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var asociado = await asociados.ObtenerAsync(id);
        if (asociado is null) return NotFound();
        return View(asociado);
    }

    [HasPermission(AsociadosPermissions.AsociadoCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarTiposAsync();
        return View();
    }

    [HasPermission(AsociadosPermissions.AsociadoCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(AsociadoInput input)
    {
        var resultado = await asociados.CrearAsync(input);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarTiposAsync();
            return View(input);
        }
        TempData["Ok"] = $"Asociado {resultado.Valor!.Codigo} registrado.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(AsociadosPermissions.AsociadoEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var asociado = await asociados.ObtenerAsync(id);
        if (asociado is null) return NotFound();
        await CargarTiposAsync();
        return View(asociado);
    }

    [HasPermission(AsociadosPermissions.AsociadoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, AsociadoInput input)
    {
        var resultado = await asociados.EditarAsync(id, input);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarTiposAsync();
            return View(input);
        }
        TempData["Ok"] = "Asociado actualizado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(AsociadosPermissions.AsociadoAnular)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id)
    {
        var resultado = await asociados.AnularAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Asociado anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(AsociadosPermissions.AsociadoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(Guid id, EstadoAsociado estado)
    {
        var resultado = await asociados.CambiarEstadoAsync(id, estado);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Estado actualizado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(AsociadosPermissions.HomologacionEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IniciarHomologacion(Guid id)
    {
        var resultado = await homologacion.IniciarAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Homologación iniciada." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(AsociadosPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, int? tipoId, EstadoAsociado? estado)
    {
        var bytes = await exportService.DirectorioExcelAsync(new AsociadoFiltro(texto, tipoId, estado));
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"asociados-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    [HasPermission(AsociadosPermissions.Exportar)]
    public async Task<IActionResult> FichaPdf(Guid id)
    {
        var bytes = await exportService.FichaPdfAsync(id);
        if (bytes is null) return NotFound();
        return File(bytes, "application/pdf", $"ficha-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    private async Task CargarTiposAsync() =>
        ViewBag.Tipos = await tipos.ListarAsync();
}
