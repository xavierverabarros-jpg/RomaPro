using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Domain.Common;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class Repository<TEntity>(AppDbContext db) : IRepository<TEntity> where TEntity : EntityBase
{
    protected readonly AppDbContext Db = db;

    public async Task<TEntity?> ObtenerPorIdAsync(Guid id, params Expression<Func<TEntity, object>>[] includes)
    {
        var query = Db.Set<TEntity>().AsQueryable();
        foreach (var inc in includes) query = query.Include(inc);
        return await query.FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<TEntity?> ObtenerPrimeroAsync(Expression<Func<TEntity, bool>> filtro, params Expression<Func<TEntity, object>>[] includes)
    {
        var query = Db.Set<TEntity>().AsQueryable();
        foreach (var inc in includes) query = query.Include(inc);
        return await query.FirstOrDefaultAsync(filtro);
    }

    public async Task<IReadOnlyList<TEntity>> ListarAsync(Expression<Func<TEntity, bool>>? filtro = null, params Expression<Func<TEntity, object>>[] includes)
    {
        var query = Db.Set<TEntity>().AsQueryable();
        foreach (var inc in includes) query = query.Include(inc);
        if (filtro != null) query = query.Where(filtro);
        return await query.ToListAsync();
    }

    public async Task<(IReadOnlyList<TEntity> Items, int Total)> ListarPagedAsync(
        int pagina, int tamanoPagina,
        Expression<Func<TEntity, bool>>? filtro = null,
        Expression<Func<TEntity, object>>[]? includes = null,
        Expression<Func<TEntity, object>>? ordenPor = null, bool descendente = false)
    {
        var query = Db.Set<TEntity>().AsQueryable();
        if (filtro != null) query = query.Where(filtro);
        if (includes != null) foreach (var inc in includes) query = query.Include(inc);
        var total = await query.CountAsync();
        if (ordenPor != null)
            query = descendente ? query.OrderByDescending(ordenPor) : query.OrderBy(ordenPor);
        else
            query = query.OrderBy(e => e.Id);
        var items = await query.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToListAsync();
        return (items, total);
    }

    public async Task AgregarAsync(TEntity entidad) => await Db.Set<TEntity>().AddAsync(entidad);
    public void Modificar(TEntity entidad) => Db.Set<TEntity>().Update(entidad);

    public void Anular(TEntity entidad)
    {
        entidad.Anulado = true; // el interceptor estampa quién/cuándo y registra AuditLog
        Db.Set<TEntity>().Update(entidad);
    }

    public void EliminarFisico(TEntity entidad) => Db.Set<TEntity>().Remove(entidad);

    public async Task GuardarCambiosAsync() => await Db.SaveChangesAsync();
}

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task<int> GuardarCambiosAsync() => db.SaveChangesAsync();
}
