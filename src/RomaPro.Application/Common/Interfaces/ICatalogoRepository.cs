using System.Linq.Expressions;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Common.Interfaces;

/// <summary>Repositorio para catálogos de clave entera (TipoAsociado, TipoDocumento, plantillas).</summary>
public interface ICatalogoRepository<T> where T : CatalogoBase
{
    Task<T?> ObtenerPorIdAsync(int id);
    Task<IReadOnlyList<T>> ListarAsync(Expression<Func<T, bool>>? filtro = null);
    Task AgregarAsync(T entidad);
}
