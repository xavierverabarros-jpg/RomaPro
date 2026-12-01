using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class AsociadoRepository(AppDbContext db) : IAsociadoRepository
{
    public async Task<(IReadOnlyList<Asociado> Items, int Total)> BuscarAsync(AsociadoFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.Asociados.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(a =>
                a.RazonSocial.Contains(t) ||
                a.Codigo.Contains(t) ||
                a.IdentificacionFiscal.Contains(t) ||
                (a.NombreComercial != null && a.NombreComercial.Contains(t)));
        }
        if (filtro.Estado.HasValue)
            query = query.Where(a => a.Estado == filtro.Estado.Value);
        if (filtro.TipoAsociadoId.HasValue)
            query = query.Where(a => a.Tipos.Any(t => t.TipoAsociadoId == filtro.TipoAsociadoId.Value));

        var total = await query.CountAsync();
        var items = await query
            .Include(a => a.Tipos).ThenInclude(t => t.TipoAsociado)
            .OrderBy(a => a.Codigo)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<Asociado?> ObtenerFichaAsync(Guid id)
    {
        return await db.Asociados
            .Include(a => a.Tipos).ThenInclude(t => t.TipoAsociado)
            .Include(a => a.Documentos).ThenInclude(d => d.TipoDocumento)
            .Include(a => a.Contactos)
            .Include(a => a.Homologaciones).ThenInclude(h => h.Items)
            .Include(a => a.Evaluaciones)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<string> SiguienteCodigoAsync()
    {
        // Correlativo ASO-000N; se calcula del máximo existente (consultas parametrizadas por EF)
        var maximo = await db.Asociados
            .OrderByDescending(a => a.Codigo)
            .Select(a => a.Codigo)
            .FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"ASO-{numero + 1:D4}";
    }
}

public class DocumentoAsociadoRepository(AppDbContext db) : IDocumentoAsociadoRepository
{
    public async Task<IReadOnlyList<DocumentoAsociado>> PorVencerAsync(int dias)
    {
        var hoy = DateTime.Today;
        var limite = hoy.Date.AddDays(dias);
        return await db.DocumentosAsociado
            .Include(d => d.Asociado)
            .Include(d => d.TipoDocumento)
            .Where(d => d.FechaVencimiento != null && d.FechaVencimiento <= limite)
            .OrderBy(d => d.FechaVencimiento)
            .ToListAsync();
    }
}

public class HomologacionRepository(AppDbContext db) : IHomologacionRepository
{
    public Task<Homologacion?> ObtenerConItemsAsync(Guid id) =>
        db.Homologaciones
            .Include(h => h.Items).ThenInclude(i => i.PlantillaItem)
            .Include(h => h.ChecklistPlantilla)
            .FirstOrDefaultAsync(h => h.Id == id);

    public Task<Homologacion?> ObtenerActivaAsync(Guid asociadoId) =>
        db.Homologaciones
            .Include(h => h.Items).ThenInclude(i => i.PlantillaItem)
            .Include(h => h.ChecklistPlantilla)
            .FirstOrDefaultAsync(h => h.AsociadoId == asociadoId && h.Estado == EstadoHomologacion.EnProceso);
}
