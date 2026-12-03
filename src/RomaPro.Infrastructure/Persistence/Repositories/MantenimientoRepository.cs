using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class ActivoRepository(AppDbContext db) : IActivoRepository
{
    public Task<Activo?> ObtenerFichaAsync(Guid id) =>
        db.Activos
            .Include(a => a.Categoria)
            .Include(a => a.Responsable)
            .Include(a => a.OrdenesTrabajo)
            .Include(a => a.Planes)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<(IReadOnlyList<Activo> Items, int Total)> BuscarAsync(ActivoFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.Activos.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(a => a.Codigo.Contains(t) || a.Nombre.Contains(t)
                || (a.Fabricante != null && a.Fabricante.Contains(t))
                || (a.NumeroSerie != null && a.NumeroSerie.Contains(t)));
        }
        if (filtro.CategoriaId.HasValue) query = query.Where(a => a.CategoriaId == filtro.CategoriaId.Value);
        if (filtro.Criticidad.HasValue) query = query.Where(a => a.Criticidad == filtro.Criticidad.Value);
        if (filtro.Estado.HasValue) query = query.Where(a => a.Estado == filtro.Estado.Value);
        if (filtro.Visible.HasValue) query = query.Where(a => a.VisibleEnCatalogo == filtro.Visible.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(a => a.Categoria)
            .Include(a => a.Responsable)
            .OrderBy(a => a.Codigo)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<bool> ExisteCodigoAsync(string codigo, Guid? excluyendoId = null) =>
        db.Activos.AnyAsync(a => a.Codigo == codigo && (excluyendoId == null || a.Id != excluyendoId.Value));

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.Activos.OrderByDescending(a => a.Codigo).Select(a => a.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"ACT-{numero + 1:D4}";
    }

    public async Task<IReadOnlyList<Activo>> OperativosAsync() =>
        await db.Activos
            .Where(a => a.VisibleEnCatalogo && a.Estado != EstadoActivo.Baja)
            .OrderBy(a => a.Nombre)
            .ToListAsync();

    public Task<bool> TieneOrdenesVivasAsync(Guid activoId) =>
        db.OrdenesTrabajo.AnyAsync(o => o.ActivoId == activoId && !o.Anulado
            && (o.Estado == EstadoOrdenTrabajo.Abierta || o.Estado == EstadoOrdenTrabajo.EnProceso));
}

public class OrdenTrabajoRepository(AppDbContext db) : IOrdenTrabajoRepository
{
    public Task<OrdenDeTrabajo?> ObtenerConDetallesAsync(Guid id) =>
        db.OrdenesTrabajo
            .Include(o => o.Activo)
            .Include(o => o.TecnicoAsignado)
            .Include(o => o.PlanPreventivo)
            .Include(o => o.Repuestos).ThenInclude(r => r.Articulo)
            .Include(o => o.Repuestos).ThenInclude(r => r.Bodega)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<(IReadOnlyList<OrdenDeTrabajo> Items, int Total)> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.OrdenesTrabajo.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(o => o.Codigo.Contains(t) || o.Titulo.Contains(t)
                || (o.Descripcion != null && o.Descripcion.Contains(t)));
        }
        if (filtro.ActivoId.HasValue) query = query.Where(o => o.ActivoId == filtro.ActivoId.Value);
        if (filtro.Tipo.HasValue) query = query.Where(o => o.Tipo == filtro.Tipo.Value);
        if (filtro.Estado.HasValue) query = query.Where(o => o.Estado == filtro.Estado.Value);
        if (filtro.Prioridad.HasValue) query = query.Where(o => o.Prioridad == filtro.Prioridad.Value);
        if (filtro.TecnicoAsignadoId.HasValue) query = query.Where(o => o.TecnicoAsignadoId == filtro.TecnicoAsignadoId.Value);
        if (filtro.Desde.HasValue) query = query.Where(o => o.FechaCreacion >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue) query = query.Where(o => o.FechaCreacion <= filtro.Hasta.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(o => o.Activo)
            .Include(o => o.TecnicoAsignado)
            .Include(o => o.Repuestos)
            .OrderByDescending(o => o.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.OrdenesTrabajo.OrderByDescending(o => o.Codigo).Select(o => o.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 3 && int.TryParse(maximo[3..], out var n)) numero = n;
        return $"OT-{numero + 1:D4}";
    }

    public async Task<IReadOnlyList<OrdenDeTrabajo>> EnRangoAsync(DateTime desde, DateTime hasta)
    {
        var hastaFin = hasta.Date.AddDays(1);
        return await db.OrdenesTrabajo
            .Include(o => o.Activo)
            .Include(o => o.Repuestos).ThenInclude(r => r.Articulo)
            .Where(o =>
                (o.FechaProgramada.HasValue && o.FechaProgramada.Value >= desde.Date && o.FechaProgramada.Value < hastaFin)
                || (o.CompletadaFecha.HasValue && o.CompletadaFecha.Value >= desde.Date && o.CompletadaFecha.Value < hastaFin)
                || (o.FechaCreacion >= desde.Date && o.FechaCreacion < hastaFin))
            .ToListAsync();
    }

    public Task<bool> TieneEnProcesoAsync(Guid activoId) =>
        db.OrdenesTrabajo.AnyAsync(o => o.ActivoId == activoId && !o.Anulado
            && o.Estado == EstadoOrdenTrabajo.EnProceso);
}

public class PlanPreventivoRepository(AppDbContext db) : IPlanPreventivoRepository
{
    public Task<PlanPreventivo?> ObtenerConDetallesAsync(Guid id) =>
        db.PlanesPreventivos.Include(p => p.Activo).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<(IReadOnlyList<PlanPreventivo> Items, int Total)> BuscarAsync(int pagina, int tamanoPagina, bool? vigente = null)
    {
        var query = db.PlanesPreventivos.Include(p => p.Activo).AsQueryable();
        if (vigente.HasValue) query = query.Where(p => p.Vigente == vigente.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.ProximaGeneracion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<PlanPreventivo>> VencidosAsync(DateTime hoy) =>
        await db.PlanesPreventivos
            .Include(p => p.Activo)
            .Where(p => p.Vigente && p.ProximaGeneracion <= hoy)
            .ToListAsync();

    public Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId = null) =>
        db.PlanesPreventivos.AnyAsync(p => p.Nombre == nombre && (excluyendoId == null || p.Id != excluyendoId.Value));
}
