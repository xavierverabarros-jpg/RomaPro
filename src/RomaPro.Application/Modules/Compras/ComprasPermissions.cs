using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Compras;

public static class ComprasPermissions
{
    public const string Prefijo = "Compras.";

    public const string Acceder = "Compras.Acceder";
    public const string RequisicionVer = "Compras.Requisicion.Ver";
    public const string RequisicionCrear = "Compras.Requisicion.Crear";
    public const string RequisicionEditar = "Compras.Requisicion.Editar";
    public const string RequisicionAnular = "Compras.Requisicion.Anular";
    /// <summary>Nivel 1 = Jefatura (montos hasta Nivel1HastaMonto).</summary>
    public const string AprobarNivel1 = "Compras.Requisicion.AprobarNivel1";
    /// <summary>Nivel 2 = Gerencia.</summary>
    public const string AprobarNivel2 = "Compras.Requisicion.AprobarNivel2";
    /// <summary>Nivel 3 = Administrador (montos superiores).</summary>
    public const string AprobarNivel3 = "Compras.Requisicion.AprobarNivel3";
    public const string OrdenVer = "Compras.Orden.Ver";
    public const string OrdenCrear = "Compras.Orden.Crear";
    public const string OrdenEditar = "Compras.Orden.Editar";
    /// <summary>Solicitar cotizaciones, registrar respuestas y adjudicar.</summary>
    public const string CotizacionVer = "Compras.Cotizacion.Ver";
    public const string CotizacionEditar = "Compras.Cotizacion.Editar";
    /// <summary>Registrar recepciones detalladas de OC (ingresos a Inventarios).</summary>
    public const string RecepcionVer = "Compras.Recepcion.Ver";
    public const string RecepcionRegistrar = "Compras.Recepcion.Registrar";
    /// <summary>Registrar facturas del proveedor, conciliar y resolver discrepancias.</summary>
    public const string FacturaVer = "Compras.Factura.Ver";
    public const string FacturaEditar = "Compras.Factura.Editar";
    public const string Exportar = "Compras.Exportar";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Compras", "Módulo", "Acceder", "Acceder al módulo de Compras"),
        new(RequisicionVer, "Compras", "Requisicion", "Ver", "Ver requisiciones de compra"),
        new(RequisicionCrear, "Compras", "Requisicion", "Crear", "Crear requisiciones propias"),
        new(RequisicionEditar, "Compras", "Requisicion", "Editar", "Editar requisiciones propias en borrador"),
        new(RequisicionAnular, "Compras", "Requisicion", "Anular", "Anular requisiciones"),
        new(AprobarNivel1, "Compras", "Requisicion", "AprobarNivel1", "Aprobar requisiciones de nivel 1 (Jefatura)"),
        new(AprobarNivel2, "Compras", "Requisicion", "AprobarNivel2", "Aprobar requisiciones de nivel 2 (Gerencia)"),
        new(AprobarNivel3, "Compras", "Requisicion", "AprobarNivel3", "Aprobar requisiciones de nivel 3 (Administrador)"),
        new(OrdenVer, "Compras", "Orden", "Ver", "Ver órdenes de compra"),
        new(OrdenCrear, "Compras", "Orden", "Crear", "Emitir órdenes de compra"),
        new(OrdenEditar, "Compras", "Orden", "Editar", "Gestionar estados y anular órdenes"),
        new(CotizacionVer, "Compras", "Cotizacion", "Ver", "Ver cotizaciones y comparativo"),
        new(CotizacionEditar, "Compras", "Cotizacion", "Editar", "Solicitar cotizaciones, registrar respuestas y adjudicar"),
        new(RecepcionVer, "Compras", "Recepcion", "Ver", "Ver recepciones detalladas de órdenes de compra"),
        new(RecepcionRegistrar, "Compras", "Recepcion", "Registrar", "Registrar recepciones (genera ingresos a inventario)"),
        new(FacturaVer, "Compras", "Factura", "Ver", "Ver facturas de proveedores y su conciliación"),
        new(FacturaEditar, "Compras", "Factura", "Editar", "Registrar facturas, conciliar y resolver discrepancias"),
        new(Exportar, "Compras", "Exportar", "Ejecutar", "Exportar listados a Excel")
    ];
}
