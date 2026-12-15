using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Compras;

/// <summary>Registro del módulo Compras: permisos y entradas de menú.</summary>
public class ModuloCompras : IModuloRegistro
{
    public string Codigo => "Compras";

    public PermissionDefinition[] Permisos => ComprasPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("Compras", "Requisiciones", "Compras", "Requisiciones", "Index", "bi-cart-plus", 40, ComprasPermissions.RequisicionVer),
        new("Compras", "Mis solicitudes", "Compras", "MisRequisiciones", "Index", "bi-file-earmark-text", 41, ComprasPermissions.RequisicionCrear),
        new("Compras", "Aprobaciones pendientes", "Compras", "Aprobaciones", "Pendientes", "bi-check2-square", 42, ComprasPermissions.RequisicionVer),
        new("Compras", "Órdenes de compra", "Compras", "Ordenes", "Index", "bi-receipt", 43, ComprasPermissions.OrdenVer),
        new("Compras", "Cotizaciones", "Compras", "Cotizaciones", "Index", "bi-tags", 44, ComprasPermissions.CotizacionVer),
        new("Compras", "Recepciones", "Compras", "Recepciones", "Index", "bi-box-arrow-in-down", 45, ComprasPermissions.RecepcionVer),
        new("Compras", "Facturas", "Compras", "Facturas", "Index", "bi-file-earmark-ruled", 46, ComprasPermissions.FacturaVer),
        new("Compras", "Reportes Compras", "Compras", "Reportes", "Index", "bi-bar-chart", 47, ComprasPermissions.OrdenVer)
    ];
}
