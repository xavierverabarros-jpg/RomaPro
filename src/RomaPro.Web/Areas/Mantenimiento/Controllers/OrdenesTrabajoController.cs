using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Application.Modules.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Mantenimiento.Controllers;

[Area("Mantenimiento")]
public class OrdenesTrabajoController(
    IOrdenTrabajoService ordenes,
    IActivoService activos,
    IArticuloRepository articulosInv,
    IBodegaRepository bodegasInv,
    IEmpleadoRepository empleados,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(MantenimientoPermissions.OrdenVer)]
    public async Task<IActionResult> Index(string? texto, Guid? activoId, TipoOrdenTrabajo? tipo,
        EstadoOrdenTrabajo? estado, PrioridadOrden? prioridad, int pagina = 1)
    {
        var resultado = await ordenes.BuscarAsync(
            new OrdenFiltro(texto, activoId, tipo, estado, prioridad, null, null, null), pagina, 20);
        ViewBag.Filtro = (texto, activoId, tipo, estado, prioridad);
        ViewBag.Tipos = new SelectList(
            Enum.GetValues<TipoOrdenTrabajo>().Select(t => new { Id = (int)t, Nombre = t.ToString() }),
            "Id", "Nombre");
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoOrdenTrabajo>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        ViewBag.Prioridades = new SelectList(
            Enum.GetValues<PrioridadOrden>().Select(p => new { Id = (int)p, Nombre = p.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(MantenimientoPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, Guid? activoId, TipoOrdenTrabajo? tipo,
        EstadoOrdenTrabajo? estado, PrioridadOrden? prioridad)
    {
        var bytes = await export.OrdenesTrabajoExcelAsync(
            new OrdenFiltro(texto, activoId, tipo, estado, prioridad, null, null, null));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ordenes-trabajo-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HasPermission(MantenimientoPermissions.OrdenVer)]
    public async Task<IActionResult> Ficha(Guid id)
    {
        var orden = await ordenes.ObtenerAsync(id);
        if (orden is null) return NotFound();
        return View(orden);
    }

    [HasPermission(MantenimientoPermissions.OrdenCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarSelectoresAsync();
        return View();
    }

    [HasPermission(MantenimientoPermissions.OrdenCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(OrdenTrabajoInput input)
    {
        var resultado = await ordenes.CrearAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            return View(input);
        }
        TempData["Ok"] = $"OT {resultado.Valor!.Codigo} creada.";
        return RedirectToAction(nameof(Ficha), new { id = resultado.Valor.Id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var orden = await ordenes.ObtenerAsync(id);
        if (orden is null) return NotFound();
        if (orden.Estado != "Abierta")
        {
            TempData["Error"] = "Solo las OTs Abiertas pueden editarse.";
            return RedirectToAction(nameof(Ficha), new { id });
        }
        await CargarSelectoresAsync();
        ViewBag.OrdenId = id;
        return View(new OrdenTrabajoInput(orden.ActivoId, Enum.Parse<TipoOrdenTrabajo>(orden.Tipo),
            orden.Titulo, orden.Descripcion, Enum.Parse<PrioridadOrden>(orden.Prioridad),
            orden.TecnicoAsignadoId, orden.FechaProgramada));
    }

    [HasPermission(MantenimientoPermissions.OrdenEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, OrdenTrabajoInput input)
    {
        var resultado = await ordenes.EditarAsync(id, input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            ViewBag.OrdenId = id;
            return View(input);
        }
        TempData["Ok"] = "OT actualizada.";
        return RedirectToAction(nameof(Ficha), new { id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarRepuesto(Guid id, OrdenRepuestoInput input)
    {
        var resultado = await ordenes.AgregarRepuestoAsync(id, input, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Repuesto agregado." : resultado.Error;
        return RedirectToAction(nameof(Ficha), new { id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuitarRepuesto(Guid id, Guid lineaId)
    {
        var resultado = await ordenes.QuitarRepuestoAsync(id, lineaId, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Repuesto quitado." : resultado.Error;
        return RedirectToAction(nameof(Ficha), new { id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iniciar(Guid id)
    {
        var resultado = await ordenes.IniciarAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "OT iniciada; el activo pasó a EnMantenimiento." : resultado.Error;
        return RedirectToAction(nameof(Ficha), new { id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpGet]
    public async Task<IActionResult> Completar(Guid id)
    {
        var orden = await ordenes.ObtenerAsync(id);
        if (orden is null) return NotFound();
        if (orden.Estado != "EnProceso")
        {
            TempData["Error"] = "Solo una OT EnProceso puede completarse.";
            return RedirectToAction(nameof(Ficha), new { id });
        }
        return View(orden);
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Completar(Guid id, CompletarOrdenInput input)
    {
        var resultado = await ordenes.CompletarAsync(id, input, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "OT completada; repuestos descargados de inventario." : resultado.Error;
        return resultado.Exito
            ? RedirectToAction(nameof(Ficha), new { id })
            : RedirectToAction(nameof(Completar), new { id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(Guid id, string motivo)
    {
        var resultado = await ordenes.CancelarAsync(id, motivo ?? "", User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "OT cancelada." : resultado.Error;
        return RedirectToAction(nameof(Ficha), new { id });
    }

    [HasPermission(MantenimientoPermissions.OrdenEjecutar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReintentarConsumo(Guid id)
    {
        var resultado = await ordenes.ReintentarConsumoAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Consumo de repuestos registrado." : resultado.Error;
        return RedirectToAction(nameof(Ficha), new { id });
    }

    private async Task CargarSelectoresAsync()
    {
        ViewBag.Activos = new SelectList(await activos.BuscarAsync(
            new ActivoFiltro(null, null, null, null, true), 1, 500).ContinueWith(t => t.Result.Items),
            "Id", "Nombre");
        ViewBag.ActivosList = await activos.BuscarAsync(
            new ActivoFiltro(null, null, null, null, true), 1, 500).ContinueWith(t => t.Result.Items);
        var (empleadosEntidades, _) = await empleados.BuscarAsync(
            new RomaPro.Application.Modules.TalentoHumano.Dtos.EmpleadoFiltro(null, null, null,
                RomaPro.Domain.Entities.TalentoHumano.EstadoEmpleado.Activo), 1, 500);
        ViewBag.EmpleadosList = empleadosEntidades;
    }
}
