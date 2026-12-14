using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Notificaciones;

public static class NotificacionesPermissions
{
    public const string Prefijo = "Notificaciones.";

    public const string Acceder = "Notificaciones.Acceder";
    public const string BandejaVer = "Notificaciones.Bandeja.Ver";
    public const string AlertasVer = "Notificaciones.Alertas.Ver";
    /// <summary>Bitácora de envíos de email y reencolado (administración).</summary>
    public const string EnviosVer = "Notificaciones.Envios.Ver";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Notificaciones", "Módulo", "Acceder", "Acceder al módulo de Notificaciones"),
        new(BandejaVer, "Notificaciones", "Bandeja", "Ver", "Ver y gestionar la bandeja personal de notificaciones"),
        new(AlertasVer, "Notificaciones", "Alertas", "Ver", "Ver el panel de alertas operativas (documentos, contratos, stock, planes)"),
        new(EnviosVer, "Notificaciones", "Envios", "Ver", "Ver la bitácora de envíos de email y reencolar fallos")
    ];
}
