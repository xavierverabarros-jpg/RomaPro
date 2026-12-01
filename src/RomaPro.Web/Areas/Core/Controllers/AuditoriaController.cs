using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RomaPro.Domain.Entities.Core;
using RomaPro.Infrastructure.Persistence;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Core.Controllers;

[Area("Core")]
public class AuditoriaController(AppDbContext db) : Controller
{
    [HasPermission(RomaPro.Application.Modules.Core.CorePermissions.AuditoriaVer)]
    public async Task<IActionResult> Index(string? entidad, string? usuario, DateTime? desde, DateTime? hasta, int pagina = 1)
    {
        var tamano = 30;
        var query = db.Auditoria.AsQueryable();

        if (!string.IsNullOrWhiteSpace(entidad))
            query = query.Where(a => a.Entidad == entidad);
        if (!string.IsNullOrWhiteSpace(usuario))
            query = query.Where(a => a.UsuarioNombre.Contains(usuario));
        if (desde.HasValue)
            query = query.Where(a => a.FechaUtc >= desde.Value.ToUniversalTime());
        if (hasta.HasValue)
            query = query.Where(a => a.FechaUtc <= hasta.Value.ToUniversalTime());

        var total = await query.CountAsync();
        var registros = await query
            .OrderByDescending(a => a.FechaUtc)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync();

        var entidades = await db.Auditoria.Select(a => a.Entidad).Distinct().OrderBy(e => e).ToListAsync();
        ViewBag.Entidades = new SelectList(entidades);
        ViewBag.Filtro = (entidad, usuario, desde, hasta);
        return View(new PagedViewModel(registros, total, pagina, tamano));
    }

    public record PagedViewModel(IReadOnlyList<AuditLog> Registros, int Total, int Pagina, int Tamano);
}
