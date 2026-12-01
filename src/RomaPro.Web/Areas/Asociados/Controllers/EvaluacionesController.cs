using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Application.Modules.Asociados;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Asociados.Controllers;

[Area("Asociados")]
public class EvaluacionesController(
    IEvaluacionService evaluaciones,
    IAsociadoService asociados,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(AsociadosPermissions.EvaluacionVer)]
    public async Task<IActionResult> Index(Guid asociadoId)
    {
        var asociado = await asociados.ObtenerAsync(asociadoId);
        if (asociado is null) return NotFound();
        ViewBag.Asociado = asociado;
        return View(await evaluaciones.ListarPorAsociadoAsync(asociadoId));
    }

    [HasPermission(AsociadosPermissions.EvaluacionCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Guid asociadoId, EvaluacionInput input)
    {
        var resultado = await evaluaciones.CrearAsync(asociadoId, input,
            currentUser.UsuarioNombre ?? "sistema");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Evaluación registrada." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }
}
