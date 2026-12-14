using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Notificaciones;

/// <summary>Registro del módulo Notificaciones: permisos y entradas de menú.</summary>
public class ModuloNotificaciones : IModuloRegistro
{
    public string Codigo => "Notificaciones";

    public PermissionDefinition[] Permisos => NotificacionesPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Notificaciones", "Mi bandeja", "Notificaciones", "Bandeja", "Index", "bi-inbox", 70, NotificacionesPermissions.BandejaVer),
        new("Notificaciones", "Alertas operativas", "Notificaciones", "Alertas", "Index", "bi-bell", 71, NotificacionesPermissions.AlertasVer),
        new("Notificaciones", "Bitácora de envíos", "Notificaciones", "Envios", "Index", "bi-envelope-check", 72, NotificacionesPermissions.EnviosVer)
    ];
}
