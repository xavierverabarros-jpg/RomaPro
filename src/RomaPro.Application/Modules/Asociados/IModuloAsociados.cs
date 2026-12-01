using RomaPro.Application.Modules;
using RomaPro.Application.Modules.Asociados;

namespace RomaPro.Application.Modules.Asociados;

/// <summary>Registro del módulo Asociados: permisos y entradas de menú.</summary>
public class ModuloAsociados : IModuloRegistro
{
    public string Codigo => "Asociados";

    public PermissionDefinition[] Permisos => AsociadosPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Asociados", "Directorio", "Asociados", "Asociados", "Index", "bi-people", 20, AsociadosPermissions.AsociadoVer),
        new("Asociados", "Documentos por vencer", "Asociados", "Documentos", "PorVencer", "bi-calendar-alert", 21, AsociadosPermissions.DocumentoVer)
    ];
}
