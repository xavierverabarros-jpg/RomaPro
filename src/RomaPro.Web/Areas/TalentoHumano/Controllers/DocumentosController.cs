using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.TalentoHumano.Controllers;

[Area("TalentoHumano")]
public class DocumentosController(
    IDocumentoEmpleadoService documentos,
    IEmpleadoService empleados,
    ICatalogoRepository<TipoDocumentoEmpleado> tiposDocumento) : Controller
{
    [HasPermission(TalentoHumanoPermissions.DocumentoVer)]
    public async Task<IActionResult> Index(Guid empleadoId)
    {
        var empleado = await empleados.ObtenerAsync(empleadoId);
        if (empleado is null) return NotFound();
        ViewBag.Empleado = empleado;
        ViewBag.TiposDocumento = new SelectList(await tiposDocumento.ListarAsync(), "Id", "Nombre");
        return View(await documentos.ListarPorEmpleadoAsync(empleadoId));
    }

    [HasPermission(TalentoHumanoPermissions.DocumentoCargar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Subir(Guid empleadoId, int tipoDocumentoId,
        IFormFile archivo, DateTime? fechaEmision, DateTime? fechaVencimiento, string? observaciones)
    {
        if (archivo is null || archivo.Length == 0)
        {
            TempData["Error"] = "Debe seleccionar un archivo.";
            return RedirectToAction(nameof(Index), new { empleadoId });
        }

        await using var stream = archivo.OpenReadStream();
        var resultado = await documentos.CargarAsync(empleadoId, tipoDocumentoId,
            archivo.FileName, stream, fechaEmision, fechaVencimiento, observaciones);

        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Documento cargado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { empleadoId });
    }

    [HasPermission(TalentoHumanoPermissions.DocumentoVer)]
    public async Task<IActionResult> Descargar(Guid id)
    {
        var documento = await documentos.DescargarAsync(id);
        if (documento is null) return NotFound();
        var (contenido, contentType, nombre) = documento.Value;
        return File(contenido, contentType, nombre);
    }

    [HasPermission(TalentoHumanoPermissions.DocumentoCargar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(Guid id, Guid empleadoId)
    {
        var resultado = await documentos.EliminarAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Documento eliminado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { empleadoId });
    }
}
