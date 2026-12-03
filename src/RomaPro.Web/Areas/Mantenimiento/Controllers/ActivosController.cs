using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Application.Modules.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Mantenimiento.Controllers;

[Area("Mantenimiento")]
public class ActivosController(
    IActivoService activos,
    ICatalogoRepository<CategoriaActivo> categorias,
    IEmpleadoRepository empleados) : Controller
{
    [HasPermission(MantenimientoPermissions.ActivoVer)]
    public async Task<IActionResult> Index(string? texto, int? categoriaId,
        CriticidadActivo? criticidad, EstadoActivo? estado, int pagina = 1)
    {
        var resultado = await activos.BuscarAsync(new ActivoFiltro(texto, categoriaId, criticidad, estado, null), pagina, 20);
        ViewBag.Filtro = (texto, categoriaId, criticidad, estado);
        ViewBag.Categorias = new SelectList(await categorias.ListarAsync(), "Id", "Nombre");
        ViewBag.Criticidades = new SelectList(
            Enum.GetValues<CriticidadActivo>().Select(c => new { Id = (int)c, Nombre = c.ToString() }),
            "Id", "Nombre");
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoActivo>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(MantenimientoPermissions.ActivoVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var activo = await activos.ObtenerAsync(id);
        if (activo is null) return NotFound();
        return View(activo);
    }

    [HasPermission(MantenimientoPermissions.ActivoCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarFormularioAsync();
        return View();
    }

    [HasPermission(MantenimientoPermissions.ActivoCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(ActivoInput input)
    {
        var resultado = await activos.CrearAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarFormularioAsync();
            return View(input);
        }
        TempData["Ok"] = $"Activo {resultado.Valor!.Codigo} registrado.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(MantenimientoPermissions.ActivoEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var activo = await activos.ObtenerAsync(id);
        if (activo is null) return NotFound();
        await CargarFormularioAsync();
        return View(new ActivoInput(activo.Nombre, activo.CategoriaId, activo.UbicacionFisica,
            Enum.Parse<CriticidadActivo>(activo.Criticidad), activo.FechaCompra, activo.CostoCompra,
            activo.Fabricante, activo.Modelo, activo.NumeroSerie, activo.ResponsableEmpleadoId, activo.Notas));
    }

    [HasPermission(MantenimientoPermissions.ActivoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, ActivoInput input)
    {
        var resultado = await activos.EditarAsync(id, input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarFormularioAsync();
            return View(input);
        }
        TempData["Ok"] = "Activo actualizado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(MantenimientoPermissions.ActivoAnular)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id)
    {
        var resultado = await activos.AnularAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Activo anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(MantenimientoPermissions.ActivoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(Guid id, EstadoActivo estado)
    {
        var resultado = await activos.CambiarEstadoAsync(id, estado, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Estado actualizado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task CargarFormularioAsync()
    {
        ViewBag.Categorias = new SelectList(await categorias.ListarAsync(), "Id", "Nombre");
        ViewBag.EmpleadosList = await empleados.BuscarAsync(
            new RomaPro.Application.Modules.TalentoHumano.Dtos.EmpleadoFiltro(null, null, null,
                RomaPro.Domain.Entities.TalentoHumano.EstadoEmpleado.Activo), 1, 500).ContinueWith(
                t => t.Result.Items);
    }
}
