using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Domain.Entities.Notificaciones;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Integracion;

/// <summary>
/// Dispatcher de notificaciones personales. Implementado en Infrastructure para
/// consultar Identity (usuarios por rol/permiso) sin ciclo DI.
/// Filosofía "fail-soft": un fallo al notificar NUNCA rompe el flujo de negocio
/// del caller (se traga la excepción y queda logueada).
/// </summary>
public class NotificacionDispatcher(
    AppDbContext db,
    IPermissionChecker permisos,
    ILogger<NotificacionDispatcher> logger,
    TimeProvider time) : INotificacionDispatcher
{
    public async Task NotificarAsync(string usuarioDestinoId, TipoDto tipo, string titulo, string? mensaje = null, string? url = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(usuarioDestinoId)) return;
            titulo = Truncar(titulo, 200);
            mensaje = Truncar(mensaje, 1000);
            url = Truncar(url, 300);
            // Solo URLs relativas de la plataforma (anti inyección de esquemas externos)
            if (url is not null && !url.StartsWith('/')) url = null;

            db.Notificaciones.Add(new Notificacion
            {
                UsuarioDestinoId = usuarioDestinoId,
                Tipo = (TipoNotificacion)(int)tipo,
                Titulo = titulo,
                Mensaje = mensaje,
                Url = url,
                Leida = false
            });
            // El caller suele estar dentro de su propio SaveChanges; guardar aquí
            // garantiza que la notificación sobreviva aunque el caller falle después.
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo crear la notificación '{Titulo}' para {Usuario}", titulo, usuarioDestinoId);
        }
    }

    public async Task NotificarConPermisoAsync(string codigoPermiso, TipoDto tipo, string titulo, string? mensaje = null, string? url = null)
    {
        try
        {
            // Usuarios activos con el permiso vía RolPermiso (server-side, nunca por nombre de rol)
            var usuariosIds = await db.UserRoles
                .Join(db.RolesPermisos, ur => ur.RoleId, rp => rp.RolId, (ur, rp) => new { ur.UserId, rp.PermisoId })
                .Join(db.Permisos, x => x.PermisoId, p => p.Id, (x, p) => new { x.UserId, p.Codigo })
                .Where(x => x.Codigo == codigoPermiso)
                .Select(x => x.UserId)
                .Distinct()
                .ToListAsync();

            // Filtrar solo usuarios activos y confirmados
            var activos = await db.Users
                .Where(u => u.Activo && usuariosIds.Contains(u.Id))
                .Select(u => u.Id)
                .ToListAsync();

            foreach (var uid in activos)
                await NotificarAsync(uid, tipo, titulo, mensaje, url);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo notificar con permiso {Permiso}: '{Titulo}'", codigoPermiso, titulo);
        }
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);
}
