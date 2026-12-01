using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Infrastructure.Persistence;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Core.Controllers;

[Area("Core")]
public class UsuariosController(
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles,
    IPermissionChecker permisos,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.UsuariosVer)]
    public async Task<IActionResult> Index()
    {
        var lista = await users.Users.OrderBy(u => u.Email).ToListAsync();
        var filas = new List<(ApplicationUser Usuario, IList<string> Roles, bool Bloqueado)>();
        foreach (var u in lista)
        {
            var rolesUsuario = await users.GetRolesAsync(u);
            var bloqueado = await users.IsLockedOutAsync(u);
            filas.Add((u, rolesUsuario, bloqueado));
        }
        return View(filas);
    }

    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.UsuariosCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(string email, string nombreCompleto, string password)
    {
        var nuevo = new ApplicationUser
        {
            UserName = email, Email = email, EmailConfirmed = true,
            NombreCompleto = nombreCompleto, Activo = true,
            FechaCreacion = DateTime.UtcNow, CreadoPor = currentUser.UsuarioNombre
        };
        var resultado = await users.CreateAsync(nuevo, password);
        if (!resultado.Succeeded)
        {
            foreach (var e in resultado.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.UsuariosEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(string id)
    {
        var usuario = await users.FindByIdAsync(id);
        if (usuario is null) return NotFound();
        ViewBag.TodosRoles = await roles.Roles.Select(r => r.Name).ToListAsync();
        ViewBag.RolesUsuario = await users.GetRolesAsync(usuario);
        return View(usuario);
    }

    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.UsuariosEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(string id, string nombreCompleto, bool activo, string[] rolesSeleccionados)
    {
        var usuario = await users.FindByIdAsync(id);
        if (usuario is null) return NotFound();

        usuario.NombreCompleto = nombreCompleto;
        usuario.Activo = activo;
        await users.UpdateAsync(usuario);

        var actuales = await users.GetRolesAsync(usuario);
        foreach (var quitar in actuales.Where(r => !rolesSeleccionados.Contains(r)))
            await users.RemoveFromRoleAsync(usuario, quitar);
        foreach (var agregar in rolesSeleccionados.Where(r => !actuales.Contains(r)))
            await users.AddToRoleAsync(usuario, agregar);

        // Los permisos cambian → invalidar cache RBAC global (Zero Trust: siempre server-side)
        permisos.InvalidarCache();
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.UsuariosEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desbloquear(string id)
    {
        var usuario = await users.FindByIdAsync(id);
        if (usuario is null) return NotFound();
        await users.SetLockoutEndDateAsync(usuario, null);
        return RedirectToAction(nameof(Index));
    }
}
