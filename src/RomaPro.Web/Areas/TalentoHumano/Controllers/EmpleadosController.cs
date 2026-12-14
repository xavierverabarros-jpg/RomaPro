using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.TalentoHumano.Controllers;

[Area("TalentoHumano")]
public class EmpleadosController(
    IEmpleadoService empleados,
    ICatalogoRepository<Area> areas,
    ICatalogoRepository<Cargo> cargos,
    ICurrentUserService currentUser,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(TalentoHumanoPermissions.EmpleadoVer)]
    public async Task<IActionResult> Index(string? texto, int? areaId, int? cargoId, EstadoEmpleado? estado, int pagina = 1)
    {
        var resultado = await empleados.BuscarAsync(new EmpleadoFiltro(texto, areaId, cargoId, estado), pagina, 20);
        ViewBag.Filtro = (texto, areaId, cargoId, estado);
        ViewBag.Areas = new SelectList(await areas.ListarAsync(), "Id", "Nombre");
        ViewBag.Cargos = new SelectList(await cargos.ListarAsync(), "Id", "Nombre");
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoEmpleado>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(TalentoHumanoPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, int? areaId, int? cargoId, EstadoEmpleado? estado)
    {
        var bytes = await export.EmpleadosExcelAsync(new EmpleadoFiltro(texto, areaId, cargoId, estado));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"empleados-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var empleado = await empleados.ObtenerAsync(id);
        if (empleado is null) return NotFound();
        await CargarMaestrosAsync(empleado);
        return View(empleado);
    }

    /// <summary>Autoservicio: ficha del empleado vinculado al usuario autenticado.</summary>
    [HasPermission(TalentoHumanoPermissions.EmpleadoVer)]
    public async Task<IActionResult> MiFicha()
    {
        var ficha = await empleados.ObtenerMiFichaAsync(currentUser.UsuarioId!);
        ViewBag.SinExpediente = ficha is null;
        return View("MiFicha", ficha);
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarFormularioAsync();
        return View();
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(EmpleadoInput input)
    {
        var resultado = await empleados.CrearAsync(input, currentUser.UsuarioNombre ?? "sistema");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarFormularioAsync(input);
            return View(input);
        }
        TempData["Ok"] = $"Empleado {resultado.Valor!.Codigo} registrado.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var empleado = await empleados.ObtenerAsync(id);
        if (empleado is null) return NotFound();
        await CargarFormularioAsync();
        return View(empleado);
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, EmpleadoInput input)
    {
        var resultado = await empleados.EditarAsync(id, input);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarFormularioAsync();
            return View(input);
        }
        TempData["Ok"] = "Empleado actualizado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoAnular)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id)
    {
        var resultado = await empleados.AnularAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Empleado anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(TalentoHumanoPermissions.EmpleadoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(Guid id, EstadoEmpleado estado)
    {
        var resultado = await empleados.CambiarEstadoAsync(id, estado);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Estado actualizado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task CargarMaestrosAsync(EmpleadoDto empleado)
    {
        ViewBag.Areas = await areas.ListarAsync();
        ViewBag.Cargos = await cargos.ListarAsync();
    }

    private async Task CargarFormularioAsync(EmpleadoInput? input = null)
    {
        ViewBag.Areas = new SelectList(await areas.ListarAsync(a => !a.Anulado), "Id", "Nombre", input?.AreaId);
        ViewBag.Cargos = new SelectList(await cargos.ListarAsync(c => !c.Anulado), "Id", "Nombre", input?.CargoId);
        ViewBag.UsuariosDisponibles = await empleados.UsuariosDisponiblesParaVincularAsync();
        ViewBag.EmpleadosVivos = await empleados.BuscarAsync(new EmpleadoFiltro(null, null, null, EstadoEmpleado.Activo), 1, 200);
    }
}
