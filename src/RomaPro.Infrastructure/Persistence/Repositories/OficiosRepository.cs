using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class OficioRepository(AppDbContext db) : IOficioRepository
{
    public Task<Oficio?> ObtenerConDetallesAsync(Guid id) =>
        db.Oficios
            .Include(o => o.Serie)
            .Include(o => o.TipoOficio)
            .Include(o => o.ResponsableRespuesta)
            .Include(o => o.RespondeA)
            .Include(o => o.Documentos)
            .Include(o => o.Bitacora)
            .Include(o => o.Participantes)
            .FirstOrDefaultAsync(o => o.Id == id);

    public void AgregarBitacora(OficioBitacora evento) =>
        db.Entry(evento).State = Microsoft.EntityFrameworkCore.EntityState.Added;

    public void AgregarDocumento(OficioDocumento documento) =>
        db.Entry(documento).State = Microsoft.EntityFrameworkCore.EntityState.Added;

    public async Task<(IReadOnlyList<Oficio> Items, int Total)> BuscarAsync(OficioFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.Oficios.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(o => o.Codigo.Contains(t) || o.Asunto.Contains(t)
                || o.Destinatario.Contains(t)
                || (o.Dependencia != null && o.Dependencia.Contains(t)));
        }
        if (filtro.SerieId.HasValue) query = query.Where(o => o.SerieId == filtro.SerieId.Value);
        if (filtro.TipoOficioId.HasValue) query = query.Where(o => o.TipoOficioId == filtro.TipoOficioId.Value);
        if (filtro.Direccion.HasValue) query = query.Where(o => o.Direccion == filtro.Direccion.Value);
        if (filtro.Estado.HasValue) query = query.Where(o => o.Estado == filtro.Estado.Value);
        if (filtro.ResponsableId.HasValue) query = query.Where(o => o.ResponsableRespuestaId == filtro.ResponsableId.Value);
        if (filtro.Desde.HasValue) query = query.Where(o => o.FechaOficio >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue) query = query.Where(o => o.FechaOficio <= filtro.Hasta.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(o => o.Serie)
            .Include(o => o.TipoOficio)
            .Include(o => o.ResponsableRespuesta)
            .Include(o => o.Documentos)
            .Include(o => o.Participantes)
            .OrderByDescending(o => o.FechaOficio).ThenByDescending(o => o.Codigo)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<IReadOnlyList<Oficio>> EmitidosConPlazoAsync() =>
        EmitidosImplAsync(soloConPlazo: true);

    public Task<IReadOnlyList<Oficio>> EmitidosAsync() =>
        EmitidosImplAsync(soloConPlazo: false);

    private async Task<IReadOnlyList<Oficio>> EmitidosImplAsync(bool soloConPlazo)
    {
        var query = db.Oficios
            .Include(o => o.Serie)
            .Include(o => o.TipoOficio)
            .Include(o => o.ResponsableRespuesta)
            .Where(o => o.Estado == EstadoOficio.Emitido);
        if (soloConPlazo) query = query.Where(o => o.PlazoRespuesta != null);
        var lista = await query.OrderBy(o => o.PlazoRespuesta).ToListAsync();
        return lista;
    }

    public Task<bool> ExisteCodigoAsync(string codigo, Guid? excluyendoId = null) =>
        db.Oficios.AnyAsync(o => o.Codigo == codigo && (excluyendoId == null || o.Id != excluyendoId.Value));
}

public class OficiosCatalogoRepository(AppDbContext db) : IOficiosCatalogoRepository
{
    public Task<IReadOnlyList<SerieOficio>> ListarSeriesAsync() =>
        ListarImplAsync(db.OficiosSeries.OrderBy(s => s.Nombre));

    public Task<SerieOficio?> ObtenerSerieAsync(int id) =>
        db.OficiosSeries.FirstOrDefaultAsync(s => s.Id == id);

    public Task<bool> ExisteSerieAsync(string nombre, int? excluyendoId) =>
        db.OficiosSeries.AnyAsync(s => s.Nombre == nombre && (excluyendoId == null || s.Id != excluyendoId.Value));

    public async Task AgregarSerieAsync(SerieOficio serie) => await db.OficiosSeries.AddAsync(serie);
    public void AnularSerie(SerieOficio serie) => db.OficiosSeries.Update(serie);

    public Task<bool> SerieTieneOficiosAsync(int serieId) =>
        db.Oficios.AnyAsync(o => o.SerieId == serieId && !o.Anulado);

    public Task<IReadOnlyList<TipoOficio>> ListarTiposAsync() =>
        ListarImplAsync(db.OficiosTipos.OrderBy(t => t.Nombre));

    public Task<TipoOficio?> ObtenerTipoAsync(int id) =>
        db.OficiosTipos.FirstOrDefaultAsync(t => t.Id == id);

    public Task<bool> ExisteTipoAsync(string nombre, int? excluyendoId) =>
        db.OficiosTipos.AnyAsync(t => t.Nombre == nombre && (excluyendoId == null || t.Id != excluyendoId.Value));

    public async Task AgregarTipoAsync(TipoOficio tipo) => await db.OficiosTipos.AddAsync(tipo);
    public void AnularTipo(TipoOficio tipo) => db.OficiosTipos.Update(tipo);

    public Task<bool> TipoTieneOficiosAsync(int tipoId) =>
        db.Oficios.AnyAsync(o => o.TipoOficioId == tipoId && !o.Anulado);

    private static async Task<IReadOnlyList<T>> ListarImplAsync<T>(IQueryable<T> query) where T : notnull
        => await query.ToListAsync();
}
