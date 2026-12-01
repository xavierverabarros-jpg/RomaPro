using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Application.Modules.Asociados;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Asociados.Controllers;

[Area("Asociados")]
public class ContactosController(
    IContactoService contactos,
    IAsociadoService asociados,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(AsociadosPermissions.ContactoVer)]
    public async Task<IActionResult> Index(Guid asociadoId)
    {
        var asociado = await asociados.ObtenerAsync(asociadoId);
        if (asociado is null) return NotFound();
        ViewBag.Asociado = asociado;
        ViewBag.Contactos = new SelectList(await contactos.ListarPorAsociadoAsync(asociadoId), "Id", "Nombre");
        return View(await contactos.ListarInteraccionesAsync(asociadoId));
    }

    [HasPermission(AsociadosPermissions.ContactoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(Guid asociadoId, ContactoInput input)
    {
        var resultado = await contactos.CrearAsync(asociadoId, input);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Contacto agregado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }

    [HasPermission(AsociadosPermissions.ContactoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid contactoId, Guid asociadoId, ContactoInput input)
    {
        var resultado = await contactos.EditarAsync(contactoId, input);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Contacto actualizado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }

    [HasPermission(AsociadosPermissions.ContactoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(Guid contactoId, Guid asociadoId)
    {
        var resultado = await contactos.EliminarAsync(contactoId);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Contacto eliminado." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }

    [HasPermission(AsociadosPermissions.ContactoEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarInteraccion(Guid asociadoId, InteraccionInput input)
    {
        var resultado = await contactos.RegistrarInteraccionAsync(asociadoId, input,
            currentUser.UsuarioNombre ?? "sistema");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Interacción registrada." : resultado.Error;
        return RedirectToAction(nameof(Index), new { asociadoId });
    }
}
