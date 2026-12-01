using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Core;

public class ModuloCore : IModuloRegistro
{
    public string Codigo => "Core";

    public PermissionDefinition[] Permisos => CorePermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Core", "Inicio", null, "Home", "Index", "bi-house-door", 1, CorePermissions.Acceder),
        new("Core", "Usuarios", "Core", "Usuarios", "Index", "bi-person-gear", 90, CorePermissions.UsuariosVer),
        new("Core", "Roles y permisos", "Core", "Roles", "Index", "bi-shield-lock", 91, CorePermissions.RolesVer),
        new("Core", "Auditoría", "Core", "Auditoria", "Index", "bi-journal-text", 92, CorePermissions.AuditoriaVer)
    ];
}
