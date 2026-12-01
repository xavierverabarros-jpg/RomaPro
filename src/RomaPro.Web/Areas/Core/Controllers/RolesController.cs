using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Domain.Entities.Core;
using RomaPro.Infrastructure.Persistence;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Core.Controllers;

[Area("Core")]
public class RolesController(
    RoleManager<ApplicationRole> roles,
    UserManager<ApplicationUser> users,
    AppDbContext db,
    IPermissionChecker permisos,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.RolesVer)]
    public async Task<IActionResult> Index()
    {
        var lista = await db.Roles.OrderBy(r => r.Name).ToListAsync();
        var filas = new List<(ApplicationRole Rol, int Usuarios, int Permisos)>();
        foreach (var r in lista)
        {
            var nUsuarios = (await users.GetUsersInRoleAsync(r.Name!)).Count;
            var nPermisos = await db.RolesPermisos.CountAsync(rp => rp.RolId == r.Id);
            filas.Add((r, nUsuarios, nPermisos));
        }
        return View(filas);
    }

    /// <summary>Matriz de permisos del rol: filas = pantallas, columnas = acciones.</summary>
    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.RolesVer)]
    public async Task<IActionResult> Permisos(string id)
    {
        var rol = await roles.FindByIdAsync(id);
        if (rol is null) return NotFound();

        var todos = await db.Permisos.OrderBy(p => p.Modulo).ThenBy(p => p.Pantalla).ThenBy(p => p.Accion).ToListAsync();
        var asignados = await db.RolesPermisos.Where(rp => rp.RolId == id).Select(rp => rp.PermisoId).ToListAsync();
        ViewBag.Rol = rol;
        ViewBag.Asignados = asignados.ToHashSet();
        return View(todos);
    }

    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.RolesEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarPermisos(string id, int[] permisosSeleccionados)
    {
        var rol = await roles.FindByIdAsync(id);
        if (rol is null) return NotFound();

        // Separación de privilegios (CWE-269): el rol Administrador solo puede ser
        // modificado por un actor que SEA Administrador (membresía real, no el permiso
        // genérico RolesEditar que podría haberse delegado).
        if (rol.Name == "Administrador")
        {
            var actorEsAdmin = currentUser.UsuarioId is not null
                && await users.IsInRoleAsync(await users.FindByIdAsync(currentUser.UsuarioId) ?? new ApplicationUser(), "Administrador");
            if (!actorEsAdmin)
                return Forbid();
        }

        // Defensa adicional: el actor no puede modificar SU PROPIO rol
        // (evita auto-elevarse o auto-despojarse rompiendo la gobernanza).
        if (id == currentUser.UsuarioId)
            return Forbid();

        var actuales = await db.RolesPermisos.Where(rp => rp.RolId == id).ToListAsync();
        var actualesIds = actuales.Select(rp => rp.PermisoId).ToHashSet();

        foreach (var quitar in actuales.Where(rp => !permisosSeleccionados.Contains(rp.PermisoId)))
            db.RolesPermisos.Remove(quitar);
        foreach (var agregar in permisosSeleccionados.Where(pid => !actualesIds.Contains(pid)))
            db.RolesPermisos.Add(new RolPermiso { RolId = id, PermisoId = agregar });

        await db.SaveChangesAsync();
        permisos.InvalidarCache(); // los menús/autorizaciones refrescan de inmediato
        return RedirectToAction(nameof(Permisos), new { id });
    }

    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.RolesEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(string nombre, string? descripcion)
    {
        if (!string.IsNullOrWhiteSpace(nombre) && !await roles.RoleExistsAsync(nombre))
            await roles.CreateAsync(new ApplicationRole(nombre) { Descripcion = descripcion });
        return RedirectToAction(nameof(Index));
    }
}
