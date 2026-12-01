using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Infrastructure.Persistence.Repositories;

/// <summary>Repositorio para catálogos de clave entera (TipoAsociado, TipoDocumento, plantillas).</summary>
public class CatalogoRepository<T>(AppDbContext db) : ICatalogoRepository<T> where T : CatalogoBase
{
    public Task<T?> ObtenerPorIdAsync(int id) => db.Set<T>().FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IReadOnlyList<T>> ListarAsync(Expression<Func<T, bool>>? filtro = null)
    {
        var query = db.Set<T>().AsQueryable();
        if (filtro != null) query = query.Where(filtro);
        return await query.ToListAsync();
    }

    public async Task AgregarAsync(T entidad) => await db.Set<T>().AddAsync(entidad);
}
