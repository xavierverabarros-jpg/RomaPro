using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RomaPro.Application.Common.Interfaces;

using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Auth;

/// <summary>
/// Verificación RBAC server-side: consulta RolPermiso en BD con cache en memoria
/// segmentada por época. Al cambiar roles/permisos, InvalidarCache genera una época
/// nueva y todas las entradas previas dejan de aplicarse (invalidación O(1)).
/// Zero Trust: los permisos NUNCA se leen de la cookie (quedarían obsoletos).
/// </summary>
public class PermissionChecker(AppDbContext db, IMemoryCache cache) : IPermissionChecker
{
    private const string KeyEpoca = "permisos:epoca";
    private const string KeyEpocaPublicada = "permisos:epoca-valor";
    private static readonly TimeSpan DuracionCache = TimeSpan.FromMinutes(5);

    public async Task<bool> TienePermisoAsync(string usuarioId, string codigoPermiso)
    {
        var epoca = (string?)cache.Get(KeyEpocaPublicada) ?? "0";

        return await cache.GetOrCreateAsync(Entrada(usuarioId, epoca), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = DuracionCache;
            var roleIds = db.UserRoles.Where(ur => ur.UserId == usuarioId).Select(ur => ur.RoleId);
            var permisos = await db.RolesPermisos
                .Where(rp => roleIds.Contains(rp.RolId))
                .Join(db.Permisos, rp => rp.PermisoId, p => p.Id, (rp, p) => p.Codigo)
                .Distinct()
                .ToListAsync();
            return permisos as IReadOnlyList<string>;
        }) is IReadOnlyList<string> lista && lista.Contains(codigoPermiso);
    }

    public void InvalidarCache()
    {
        var nueva = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        cache.Set(KeyEpoca, nueva);
        cache.Set(KeyEpocaPublicada, nueva);
    }

    private static string Entrada(string usuarioId, string epoca) => $"permisos:u:{usuarioId}:{epoca}";
}
