using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RomaPro.Application.Common.Interfaces;

using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Auth;

/// <summary>
/// Verificación RBAC server-side: consulta RolPermiso en BD con cache en memoria
/// segmentada por época (estática: sobrevive al scope por-request). Al cambiar
/// roles/permisos, InvalidarCache genera una época nueva y las entradas previas
/// dejan de consultarse (invalidación O(1)).
/// Zero Trust: los permisos NUNCA se leen de la cookie (quedarían obsoletos).
/// </summary>
public class PermissionChecker(AppDbContext db, IMemoryCache cache) : IPermissionChecker
{
    private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(5);
    private static string _epoca = Guid.NewGuid().ToString("N"); // arranque de proceso = época nueva

    public async Task<bool> TienePermisoAsync(string usuarioId, string codigoPermiso)
    {
        var lista = await cache.GetOrCreateAsync(CacheKey(usuarioId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = DuracionCache;
            var roleIds = db.UserRoles.Where(ur => ur.UserId == usuarioId).Select(ur => ur.RoleId);
            return await db.RolesPermisos
                .Where(rp => roleIds.Contains(rp.RolId))
                .Join(db.Permisos, rp => rp.PermisoId, p => p.Id, (rp, p) => p.Codigo)
                .Distinct()
                .ToListAsync() as IReadOnlyList<string>;
        });

        return lista?.Contains(codigoPermiso) ?? false;
    }

    public void InvalidarCache()
    {
        // Época nueva: las claves cacheadas con la época previa dejan de usarse.
        // MemoryCache in-process (una sola instancia web) hace suficiente lo volátil.
        _epoca = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
    }

    private static string CacheKey(string usuarioId) => $"permisos:u:{usuarioId}:{_epoca}";
}
