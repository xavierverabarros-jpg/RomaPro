using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Mantenimiento;

/// <summary>Registro del módulo Mantenimiento: permisos y entradas de menú.</summary>
public class ModuloMantenimiento : IModuloRegistro
{
    public string Codigo => "Mantenimiento";

    public PermissionDefinition[] Permisos => MantenimientoPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Mantenimiento", "Activos", "Mantenimiento", "Activos", "Index", "bi-tools", 60, MantenimientoPermissions.ActivoVer),
        new("Mantenimiento", "Órdenes de trabajo", "Mantenimiento", "OrdenesTrabajo", "Index", "bi-clipboard-data", 61, MantenimientoPermissions.OrdenVer),
        new("Mantenimiento", "Planes preventivos", "Mantenimiento", "Planes", "Index", "bi-calendar-check", 62, MantenimientoPermissions.PlanVer),
        new("Mantenimiento", "Indicadores", "Mantenimiento", "Indicadores", "Index", "bi-bar-chart", 63, MantenimientoPermissions.IndicadoresVer)
    ];
}
