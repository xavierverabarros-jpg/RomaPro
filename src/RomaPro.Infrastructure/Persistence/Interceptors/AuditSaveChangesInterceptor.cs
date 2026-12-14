using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Core;

namespace RomaPro.Infrastructure.Persistence;

/// <summary>
/// Interceptor de auditoría: estampa quién/cuándo en EntityBase y escribe AuditLog
/// con diff JSON (antes/después) en la misma transacción de SaveChanges.
/// Zero Trust: el usuario SIEMPRE viene de ICurrentUserService (server-side), nunca del cliente.
/// </summary>
public class AuditSaveChangesInterceptor(
    ICurrentUserService currentUser,
    TimeProvider timeProvider) : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = false,
        // Minimización de datos: nunca serializar campos sensibles en el diff
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // Propiedades de auditoría excluidas del diff (ruido)
    private static readonly string[] PropiedadesAudit =
    [
        nameof(IBaseEntity.CreadoPor), nameof(IBaseEntity.FechaCreacion),
        nameof(IBaseEntity.ModificadoPor), nameof(IBaseEntity.FechaModificacion),
        nameof(IBaseEntity.AnuladoPor), nameof(IBaseEntity.FechaAnulacion)
    ];

    // Secretos de identidad excluidos SIEMPRE del diff (CWE-532): los cambios de
    // usuario se auditan como hecho, nunca con el valor del hash/stamp.
    private static readonly string[] PropiedadesSensibles =
    [
        "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
        "PhoneNumber", "PhoneNumberConfirmed", "TwoFactorEnabled"
    ];

    // Tablas técnicas/Identity excluidas de la auditoría
    private static readonly string[] EntidadesExcluidas =
    [
        nameof(AuditLog), "IdentityUserRole<string>", "IdentityUserClaim<string>",
        "IdentityUserLogin<string>", "IdentityUserToken<string>", "RoleClaim",
        // Bandeja personal: alto volumen y sin valor de auditoría (su propio estado Leida es la trazabilidad)
        "Notificacion",
        // Bitácora de envíos email: es en sí misma la trazabilidad (estado/intentos/error)
        "EnvioEmail"
    ];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Aplicar(eventData.Context?.ChangeTracker);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Aplicar(eventData.Context?.ChangeTracker);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Aplicar(ChangeTracker? tracker)
    {
        if (tracker is null) return;
        var ahora = timeProvider.GetUtcNow().UtcDateTime;
        var usuarioId = currentUser.UsuarioId ?? "sistema";
        var usuarioNombre = currentUser.UsuarioNombre ?? "sistema";
        var ip = currentUser.Ip;

        var logs = new List<AuditLog>();

        foreach (var entry in tracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            var nombreEntidad = entry.Metadata.DisplayName();
            if (EntidadesExcluidas.Contains(nombreEntidad)) continue;

            var esEntityBase = typeof(EntityBase).IsAssignableFrom(entry.Entity.GetType());
            // Solo las entidades de negocio tienen clave Id; las técnicas (RolPermiso, Identity) se auditan sin ella
            var propId = entry.Metadata.FindPrimaryKey()?.Properties.FirstOrDefault();
            var clave = propId is null ? "n/a" : entry.Property(propId.Name).CurrentValue?.ToString() ?? "n/a";

            switch (entry.State)
            {
                case EntityState.Added:
                    if (esEntityBase)
                    {
                        var eb = (EntityBase)entry.Entity;
                        eb.FechaCreacion = ahora;
                        eb.CreadoPor = usuarioNombre;
                        if (eb.Id == Guid.Empty) eb.Id = Guid.NewGuid();
                    }
                    logs.Add(new AuditLog
                    {
                        FechaUtc = ahora, UsuarioId = usuarioId, UsuarioNombre = usuarioNombre, Ip = ip,
                        Entidad = nombreEntidad, EntidadId = clave, Accion = "Crear",
                        ValoresDespues = Serializar(entry, soloModificadas: false)
                    });
                    break;

                case EntityState.Modified:
                    if (!entry.Properties.Any(p => p.Metadata.IsPrimaryKey() || p.IsModified)) continue; // sin cambios reales
                    var esAnulacion = false;
                    if (esEntityBase)
                    {
                        var eb = (EntityBase)entry.Entity;
                        eb.FechaModificacion = ahora;
                        eb.ModificadoPor = usuarioNombre;
                        // Anulación: transición false→true
                        var anulacion = entry.Property(nameof(IBaseEntity.Anulado));
                        if (anulacion.OriginalValue is false && anulacion.CurrentValue is true)
                        {
                            eb.AnuladoPor = usuarioNombre;
                            eb.FechaAnulacion = ahora;
                        }
                        esAnulacion = anulacion.CurrentValue is true && anulacion.OriginalValue is false;
                    }
                    logs.Add(new AuditLog
                    {
                        FechaUtc = ahora, UsuarioId = usuarioId, UsuarioNombre = usuarioNombre, Ip = ip,
                        Entidad = nombreEntidad, EntidadId = clave, Accion = esAnulacion ? "Anular" : "Modificar",
                        ValoresAntes = Serializar(entry, soloModificadas: true, originales: true),
                        ValoresDespues = Serializar(entry, soloModificadas: true)
                    });
                    break;

                case EntityState.Deleted:
                    logs.Add(new AuditLog
                    {
                        FechaUtc = ahora, UsuarioId = usuarioId, UsuarioNombre = usuarioNombre, Ip = ip,
                        Entidad = nombreEntidad, EntidadId = clave, Accion = "Eliminar",
                        ValoresAntes = Serializar(entry, soloModificadas: false, originales: true)
                    });
                    break;
            }
        }

        if (logs.Count > 0)
        {
            // Se agregan al mismo ChangeTracker → misma transacción que los cambios de negocio.
            foreach (var log in logs) tracker.Context?.Set<AuditLog>().Add(log);
        }
    }

    private static string? Serializar(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry, bool soloModificadas, bool originales = false)
    {
        var valores = new Dictionary<string, object?>();
        foreach (var prop in entry.Properties)
        {
            if (prop.Metadata.IsPrimaryKey()) continue;
            if (PropiedadesAudit.Contains(prop.Metadata.Name)) continue;
            if (PropiedadesSensibles.Contains(prop.Metadata.Name)) continue;
            if (soloModificadas && !prop.IsModified) continue;
            var valor = originales ? prop.OriginalValue : prop.CurrentValue;
            valores[prop.Metadata.Name] = valor;
        }
        if (valores.Count == 0) return null;
        return JsonSerializer.Serialize(valores, JsonOpts);
    }
}
