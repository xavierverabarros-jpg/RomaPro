using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Domain.Entities.Core;

using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Auth;

/// <summary>Construye el árbol de menú del shell filtrado por los permisos reales del usuario.</summary>
public class MenuService(AppDbContext db, ICurrentUserService currentUser, IPermissionChecker permisos) : IMenuService
{
    public async Task<IReadOnlyList<MenuItemVm>> ObtenerMenuAsync()
    {
        if (!currentUser.Autenticado || currentUser.UsuarioId is null)
            return Array.Empty<MenuItemVm>();

        var entradas = await db.MenuItems
            .Where(m => m.Activo)
            .OrderBy(m => m.Orden)
            .ToListAsync();

        var visibles = new List<MenuItem>();
        foreach (var item in entradas)
        {
            if (await permisos.TienePermisoAsync(currentUser.UsuarioId, item.PermisoRequerido))
                visibles.Add(item);
        }

        // Armar árbol: primero raíces, luego hijos por PadreId
        var raices = visibles.Where(m => m.PadreId is null)
            .Select(m => AViewModel(m, visibles))
            .ToList();
        return raices;
    }

    private static MenuItemVm AViewModel(MenuItem m, List<MenuItem> todos)
    {
        var hijos = todos.Where(h => h.PadreId == m.Id)
            .Select(h => AViewModel(h, todos))
            .ToList();
        return new MenuItemVm(m.Id, m.Modulo, m.Titulo, m.Area, m.Controlador, m.Accion, m.IconoCss, hijos);
    }
}
