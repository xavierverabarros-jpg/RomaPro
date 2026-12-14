using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Oficios;

/// <summary>Registro del módulo Oficios: permisos y entradas de menú.</summary>
public class ModuloOficios : IModuloRegistro
{
    public string Codigo => "Oficios";

    public PermissionDefinition[] Permisos => OficiosPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Oficios", "Oficios", "Oficios", "Oficios", "Index", "bi-envelope-paper", 80, OficiosPermissions.OficioVer),
        new("Oficios", "Pendientes de respuesta", "Oficios", "Oficios", "Pendientes", "bi-hourglass-split", 81, OficiosPermissions.OficioVer),
        new("Oficios", "Series y tipos", "Oficios", "Catalogos", "Index", "bi-journals", 82, OficiosPermissions.SerieEditar)
    ];
}
