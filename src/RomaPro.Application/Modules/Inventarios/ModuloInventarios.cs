using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Inventarios;

/// <summary>Registro del módulo Inventarios: permisos y entradas de menú.</summary>
public class ModuloInventarios : IModuloRegistro
{
    public string Codigo => "Inventarios";

    public PermissionDefinition[] Permisos => InventariosPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Inventarios", "Artículos", "Inventarios", "Articulos", "Index", "bi-box-seam", 50, InventariosPermissions.ArticuloVer),
        new("Inventarios", "Bodegas", "Inventarios", "Bodegas", "Index", "bi-building", 51, InventariosPermissions.BodegaVer),
        new("Inventarios", "Movimientos", "Inventarios", "Movimientos", "Index", "bi-arrow-left-right", 52, InventariosPermissions.MovimientoVer),
        new("Inventarios", "Kardex", "Inventarios", "Kardex", "Index", "bi-journal-text", 53, InventariosPermissions.KardexVer),
        new("Inventarios", "Conteos físicos", "Inventarios", "Conteos", "Index", "bi-clipboard2-check", 55, InventariosPermissions.ConteoVer),
        new("Inventarios", "Reportes Inventarios", "Inventarios", "Reportes", "Index", "bi-bar-chart", 56, InventariosPermissions.MovimientoVer)
    ];
}
