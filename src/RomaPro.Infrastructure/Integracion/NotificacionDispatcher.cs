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
/// Cada notificación de bandeja encola también un email (outbox: EnvioEmail con
/// la misma fecha) cuando el usuario tiene email; el worker background lo envía
/// con reintentos. Si no hay SMTP configurado, el email queda EnColado sin
/// consumir intentos y la plataforma funciona solo con bandeja interna.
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

            var notificacion = new Notificacion
            {
                UsuarioDestinoId = usuarioDestinoId,
                Tipo = (TipoNotificacion)(int)tipo,
                Titulo = titulo!,
                Mensaje = mensaje,
                Url = url,
                Leida = false
            };
            db.Notificaciones.Add(notificacion);

            // Outbox de email: misma transacción que la notificación de bandeja
            await EncolarEmailAsync(notificacion);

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

            // Filtrar solo usuarios activos (con email para el outbox)
            var activos = await db.Users
                .Where(u => u.Activo && usuariosIds.Contains(u.Id))
                .Select(u => new { u.Id, u.Email, u.NombreCompleto })
                .ToListAsync();

            foreach (var u in activos)
                await NotificarAsync(u.Id, tipo, titulo, mensaje, url);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo notificar con permiso {Permiso}: '{Titulo}'", codigoPermiso, titulo);
        }
    }

    /// <summary>
    /// Encola el email del outbox para la notificación (mismo DbContext → misma transacción).
    /// Usuario sin email (los seed lo tienen) simplemente no genera envío.
    /// </summary>
    private async Task EncolarEmailAsync(Notificacion notificacion)
    {
        try
        {
            var usuario = await db.Users
                .Where(u => u.Id == notificacion.UsuarioDestinoId && u.Activo && u.Email != null && u.Email != "")
                .Select(u => new { u.Email, u.NombreCompleto })
                .FirstOrDefaultAsync();
            if (usuario?.Email is null) return;

            var cuerpo = PlantillaEmail(notificacion.Titulo, notificacion.Mensaje, notificacion.Url);
            db.EnviosEmail.Add(new EnvioEmail
            {
                DestinatarioEmail = usuario.Email,
                DestinatarioNombre = usuario.NombreCompleto,
                Asunto = $"RomaPro: {notificacion.Titulo}",
                Cuerpo = cuerpo,
                NotificacionId = notificacion.Id,
                Estado = EstadoEnvioEmail.EnColado,
                ProximoIntento = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo encolar el email de la notificación {NotificacionId}", notificacion.Id);
        }
    }

    /// <summary>Plantilla HTML simple con marca de la plataforma y enlace seguro.</summary>
    private static string PlantillaEmail(string titulo, string? mensaje, string? url)
    {
        var enlace = url is null ? "" : $"""
            <p style="margin-top:16px;">
              <a href="%URL_BASE%{url}" style="background:#0d6efd;color:#ffffff;padding:8px 16px;text-decoration:none;border-radius:6px;display:inline-block;">Abrir en RomaPro</a>
            </p>
            """;
        return $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#212529;">
              <div style="border-bottom:2px solid #0d6efd;padding-bottom:8px;margin-bottom:16px;">
                <span style="font-size:18px;font-weight:600;">RomaPro</span>
                <span style="color:#6c757d;font-size:13px;"> — Plataforma administrativa</span>
              </div>
              <h2 style="font-size:16px;margin:0 0 8px;">{System.Net.WebUtility.HtmlEncode(titulo)}</h2>
              <p style="font-size:14px;line-height:1.5;">{(mensaje is null ? "" : System.Net.WebUtility.HtmlEncode(mensaje))}</p>
              {enlace}
              <p style="color:#6c757d;font-size:12px;margin-top:24px;border-top:1px solid #dee2e6;padding-top:8px;">
                Mensaje automático de RomaPro. Si no espera esta notificación, ignore este correo.
              </p>
            </div>
            """;
        // %URL_BASE% lo sustituye el worker con la URL pública configurada (ver SmtpOptions.UrlBase)
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);
}
