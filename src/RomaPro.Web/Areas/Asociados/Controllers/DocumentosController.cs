using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Application.Modules.Asociados;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Asociados.Controllers;

[Area("Asociados")]
public class DocumentosController(
    IDocumentoService documentos,
    IAsociadoService asociados,
    ICatalogoRepository<TipoDocumento> tiposDocumento) : Controller
{
    [HasPermission(AsociadosPermissions.DocumentoVer)]
    public async Task<IActionResult> Index(Guid asociadoId)
    {
        var asociado = await asociados.ObtenerAsync(asociadoId);
        if (asociado is null) return NotFound();
        ViewBag.Asociado = asociado;
        ViewBag.TiposDocumento = new SelectList(await tiposDocumento.ListarAsync(), "Id", "Nombre");
        return View(await documentos.ListarPorAsociadoAsync(asociadoId));
    }

    /// <summary>Alerta transversal: documentos vencidos o por vencer en N días.</summary>
    [HasPermission(AsociadosPermissions.DocumentoVer)]
    public async Task<IActionResult> PorVencer(int dias = 30)
    {
        ViewBag.Dias = dias;
        return View(await documentos.PorVencerAsync(dias));
    }

    [HasPermission(AsociadosPermissions.DocumentoCargar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(11 * 1024 * 1024)] // 10 MB de archivo + margen del formulario
    public async Task<IActionResult> Subir(Guid asociadoId, int tipoDocumentoId,
        IFormFile archivo, DateTime? fechaEmision, DateTime? fechaVencimiento, string? observaciones)
    {
        if (archivo is null || archivo.Length == 0)
        {
            TempData["Error"] = "Debe seleccionar un archivo.";
            return RedirectToAction(nameof(Index), new { asociadoId });
        }

        await using var stream = archivo.OpenReadStream();
        var resultado = await documentos.CargarAsync(asociadoId, tipoDocumentoId,
            archivo.FileName, stream, fechaEmision, fechaVencimiento, observaciones);

        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Documento cargado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }

    /// <summary>Descarga autorizada: valida permiso server-side (previene IDOR sobre archivos).</summary>
    [HasPermission(AsociadosPermissions.DocumentoVer)]
    public async Task<IActionResult> Descargar(Guid id)
    {
        var documento = await documentos.DescargarAsync(id);
        if (documento is null) return NotFound();
        var (contenido, contentType, nombre) = documento.Value;
        return File(contenido, contentType, nombre);
    }

    [HasPermission(AsociadosPermissions.DocumentoCargar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(Guid id, Guid asociadoId)
    {
        var resultado = await documentos.EliminarAsync(id);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Documento eliminado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }

    [HasPermission(AsociadosPermissions.DocumentoCargar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verificar(Guid id, Guid asociadoId)
    {
        await documentos.MarcarVerificadoAsync(id);
        return RedirectToAction(nameof(Index), new { asociadoId });
    }
}
