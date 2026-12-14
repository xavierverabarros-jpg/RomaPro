using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Inventarios;

public static class InventariosPermissions
{
    public const string Prefijo = "Inventarios.";

    public const string Acceder = "Inventarios.Acceder";
    public const string ArticuloVer = "Inventarios.Articulo.Ver";
    public const string ArticuloCrear = "Inventarios.Articulo.Crear";
    public const string ArticuloEditar = "Inventarios.Articulo.Editar";
    public const string ArticuloAnular = "Inventarios.Articulo.Anular";
    public const string BodegaVer = "Inventarios.Bodega.Ver";
    public const string BodegaEditar = "Inventarios.Bodega.Editar";
    public const string MovimientoVer = "Inventarios.Movimiento.Ver";
    public const string MovimientoRegistrar = "Inventarios.Movimiento.Registrar";
    public const string KardexVer = "Inventarios.Kardex.Ver";
    /// <summary>Crear/gestionar conteos físicos y registrar conteos.</summary>
    public const string ConteoVer = "Inventarios.Conteo.Ver";
    public const string ConteoCerrar = "Inventarios.Conteo.Cerrar";
    public const string Exportar = "Inventarios.Exportar";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Inventarios", "Módulo", "Acceder", "Acceder al módulo de Inventarios"),
        new(ArticuloVer, "Inventarios", "Articulo", "Ver", "Ver catálogo de artículos"),
        new(ArticuloCrear, "Inventarios", "Articulo", "Crear", "Crear artículos"),
        new(ArticuloEditar, "Inventarios", "Articulo", "Editar", "Editar artículos e imágenes"),
        new(ArticuloAnular, "Inventarios", "Articulo", "Anular", "Anular artículos"),
        new(BodegaVer, "Inventarios", "Bodega", "Ver", "Ver bodegas y ubicaciones"),
        new(BodegaEditar, "Inventarios", "Bodega", "Editar", "Administrar bodegas y ubicaciones"),
        new(MovimientoVer, "Inventarios", "Movimiento", "Ver", "Ver movimientos de inventario"),
        new(MovimientoRegistrar, "Inventarios", "Movimiento", "Registrar", "Registrar movimientos (ingreso/egreso/transferencia/ajuste)"),
        new(KardexVer, "Inventarios", "Kardex", "Ver", "Consultar kardex valorizado y stock por bodega"),
        new(ConteoVer, "Inventarios", "Conteo", "Ver", "Ver y gestionar conteos físicos"),
        new(ConteoCerrar, "Inventarios", "Conteo", "Cerrar", "Cerrar conteos y autorizar ajustes de inventario"),
        new(Exportar, "Inventarios", "Exportar", "Ejecutar", "Exportar reportes de inventario")
    ];
}
