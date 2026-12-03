using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Mantenimiento;

public static class MantenimientoPermissions
{
    public const string Prefijo = "Mantenimiento.";

    public const string Acceder = "Mantenimiento.Acceder";
    public const string ActivoVer = "Mantenimiento.Activo.Ver";
    public const string ActivoCrear = "Mantenimiento.Activo.Crear";
    public const string ActivoEditar = "Mantenimiento.Activo.Editar";
    public const string ActivoAnular = "Mantenimiento.Activo.Anular";
    public const string OrdenVer = "Mantenimiento.Orden.Ver";
    public const string OrdenCrear = "Mantenimiento.Orden.Crear";
    public const string OrdenEditar = "Mantenimiento.Orden.Editar";
    public const string OrdenAnular = "Mantenimiento.Orden.Anular";
    /// <summary>Iniciar/Completar/Cancelar OT y gestionar repuestos.</summary>
    public const string OrdenEjecutar = "Mantenimiento.Orden.Ejecutar";
    public const string PlanVer = "Mantenimiento.Plan.Ver";
    public const string PlanEditar = "Mantenimiento.Plan.Editar";
    public const string PlanAnular = "Mantenimiento.Plan.Anular";
    public const string IndicadoresVer = "Mantenimiento.Indicadores.Ver";
    public const string Exportar = "Mantenimiento.Exportar";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Mantenimiento", "Módulo", "Acceder", "Acceder al módulo de Mantenimiento"),
        new(ActivoVer, "Mantenimiento", "Activo", "Ver", "Ver inventario técnico de activos"),
        new(ActivoCrear, "Mantenimiento", "Activo", "Crear", "Registrar activos"),
        new(ActivoEditar, "Mantenimiento", "Activo", "Editar", "Editar activos y cambiar estado"),
        new(ActivoAnular, "Mantenimiento", "Activo", "Anular", "Anular activos"),
        new(OrdenVer, "Mantenimiento", "Orden", "Ver", "Ver órdenes de trabajo"),
        new(OrdenCrear, "Mantenimiento", "Orden", "Crear", "Crear órdenes de trabajo"),
        new(OrdenEditar, "Mantenimiento", "Orden", "Editar", "Editar órdenes en borrador"),
        new(OrdenAnular, "Mantenimiento", "Orden", "Anular", "Anular órdenes de trabajo"),
        new(OrdenEjecutar, "Mantenimiento", "Orden", "Ejecutar", "Iniciar/completar OTs, gestionar repuestos"),
        new(PlanVer, "Mantenimiento", "Plan", "Ver", "Ver planes preventivos"),
        new(PlanEditar, "Mantenimiento", "Plan", "Editar", "Administrar planes preventivos"),
        new(PlanAnular, "Mantenimiento", "Plan", "Anular", "Anular planes preventivos"),
        new(IndicadoresVer, "Mantenimiento", "Indicadores", "Ver", "Ver indicadores de mantenimiento"),
        new(Exportar, "Mantenimiento", "Exportar", "Ejecutar", "Exportar reportes de mantenimiento")
    ];
}
