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
public class ContratosController(
    IContratoService contratos,
    IEmpleadoService empleados,
    ICatalogoRepository<TipoContrato> tiposContrato) : Controller
{
    [HasPermission(TalentoHumanoPermissions.ContratoVer)]
    public async Task<IActionResult> Index(Guid empleadoId)
    {
        var empleado = await empleados.ObtenerAsync(empleadoId);
        if (empleado is null) return NotFound();
        ViewBag.Empleado = empleado;
        ViewBag.TiposContrato = new SelectList(await tiposContrato.ListarAsync(), "Id", "Nombre");
        return View(await contratos.ListarPorEmpleadoAsync(empleadoId));
    }

    [HasPermission(TalentoHumanoPermissions.ContratoEditar)]
    [HttpGet]
    public async Task<IActionResult> Crear(Guid empleadoId)
    {
        var empleado = await empleados.ObtenerAsync(empleadoId);
        if (empleado is null) return NotFound();
        ViewBag.Empleado = empleado;
        ViewBag.TiposContrato = new SelectList(await tiposContrato.ListarAsync(), "Id", "Nombre");
        return View();
    }

    [HasPermission(TalentoHumanoPermissions.ContratoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Crear(Guid empleadoId, ContratoInput input, IFormFile? archivo)
    {
        await using var stream = archivo is { Length: > 0 } ? archivo.OpenReadStream() : null;
        var resultado = await contratos.CrearAsync(empleadoId, input, stream, archivo?.FileName);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            var empleado = await empleados.ObtenerAsync(empleadoId);
            ViewBag.Empleado = empleado;
            ViewBag.TiposContrato = new SelectList(await tiposContrato.ListarAsync(), "Id", "Nombre");
            return View(input);
        }
        TempData["Ok"] = "Contrato registrado.";
        return RedirectToAction(nameof(Index), new { empleadoId });
    }

    [HasPermission(TalentoHumanoPermissions.ContratoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finalizar(Guid id, Guid empleadoId)
    {
        var resultado = await contratos.FinalizarAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Contrato finalizado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { empleadoId });
    }

    [HasPermission(TalentoHumanoPermissions.ContratoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id, Guid empleadoId)
    {
        var resultado = await contratos.AnularAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Contrato anulado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { empleadoId });
    }

    /// <summary>Descarga con permiso server-side (anti-IDOR de adjuntos).</summary>
    [HasPermission(TalentoHumanoPermissions.ContratoVer)]
    public async Task<IActionResult> Descargar(Guid id)
    {
        var documento = await contratos.DescargarAsync(id);
        if (documento is null) return NotFound();
        var (contenido, contentType, nombre) = documento.Value;
        return File(contenido, contentType, nombre);
    }
}
