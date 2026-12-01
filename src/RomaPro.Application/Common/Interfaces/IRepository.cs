using System.Linq.Expressions;
using RomaPro.Domain.Common;

namespace RomaPro.Application.Common.Interfaces;

/// <summary>Repositorio genérico para entidades de negocio (EntityBase).</summary>
public interface IRepository<TEntity> where TEntity : EntityBase
{
    Task<TEntity?> ObtenerPorIdAsync(Guid id, params Expression<Func<TEntity, object>>[] includes);
    Task<TEntity?> ObtenerPrimeroAsync(Expression<Func<TEntity, bool>> filtro, params Expression<Func<TEntity, object>>[] includes);
    Task<IReadOnlyList<TEntity>> ListarAsync(Expression<Func<TEntity, bool>>? filtro = null, params Expression<Func<TEntity, object>>[] includes);
    Task<(IReadOnlyList<TEntity> Items, int Total)> ListarPagedAsync(
        int pagina, int tamanoPagina,
        Expression<Func<TEntity, bool>>? filtro = null,
        Expression<Func<TEntity, object>>[]? includes = null,
        Expression<Func<TEntity, object>>? ordenPor = null, bool descendente = false);
    Task AgregarAsync(TEntity entidad);
    void Modificar(TEntity entidad);
    /// <summary>Soft-delete: marca Anulado con usuario y fecha (no borra la fila).</summary>
    void Anular(TEntity entidad);
    /// <summary>Borrado físico para líneas hijas sin valor de auditoría propio.</summary>
    void EliminarFisico(TEntity entidad);
    Task GuardarCambiosAsync();
}

public interface IUnitOfWork
{
    Task<int> GuardarCambiosAsync();
}
