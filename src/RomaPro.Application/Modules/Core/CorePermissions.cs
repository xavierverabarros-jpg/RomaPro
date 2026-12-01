using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Core;

/// <summary>Códigos de permiso del núcleo (constantes para atributos + catálogo para el seeder).</summary>
public static class CorePermissions
{
    public const string Prefijo = "Core.";

    public const string Acceder = "Core.Acceder";

    public const string UsuariosVer = "Core.Usuarios.Ver";
    public const string UsuariosCrear = "Core.Usuarios.Crear";
    public const string UsuariosEditar = "Core.Usuarios.Editar";

    public const string RolesVer = "Core.Roles.Ver";
    public const string RolesEditar = "Core.Roles.Editar";

    public const string AuditoriaVer = "Core.Auditoria.Ver";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Core", "Plataforma", "Acceder", "Entrar a la plataforma"),
        new(UsuariosVer, "Core", "Usuarios", "Ver", "Ver listado y detalle de usuarios"),
        new(UsuariosCrear, "Core", "Usuarios", "Crear", "Crear usuarios"),
        new(UsuariosEditar, "Core", "Usuarios", "Editar", "Editar usuarios, roles y estado"),
        new(RolesVer, "Core", "Roles", "Ver", "Ver roles y matriz de permisos"),
        new(RolesEditar, "Core", "Roles", "Editar", "Crear/editar roles y asignar permisos"),
        new(AuditoriaVer, "Core", "Auditoria", "Ver", "Consultar bitácora de auditoría")
    ];
}
