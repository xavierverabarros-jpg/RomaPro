using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Oficios;

public static class OficiosPermissions
{
    public const string Prefijo = "Oficios.";

    public const string Acceder = "Oficios.Acceder";
    public const string OficioVer = "Oficios.Oficio.Ver";
    public const string OficioCrear = "Oficios.Oficio.Crear";
    public const string OficioEditar = "Oficios.Oficio.Editar";
    public const string OficioAnular = "Oficios.Oficio.Anular";
    /// <summary>Revisar/Aprobar/Devolver (paso EnRevision).</summary>
    public const string OficioRevisar = "Oficios.Oficio.Revisar";
    /// <summary>Firmar (PorFirmar → Emitido).</summary>
    public const string OficioFirmar = "Oficios.Oficio.Firmar";
    /// <summary>Registrar respuesta y gestionar responsable/plazo.</summary>
    public const string OficioResponder = "Oficios.Oficio.Responder";
    public const string SerieEditar = "Oficios.Serie.Editar";
    public const string TipoEditar = "Oficios.Tipo.Editar";
    public const string Exportar = "Oficios.Exportar";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Oficios", "Módulo", "Acceder", "Acceder al módulo de Control de Oficios"),
        new(OficioVer, "Oficios", "Oficio", "Ver", "Ver oficios y su ficha"),
        new(OficioCrear, "Oficios", "Oficio", "Crear", "Crear oficios"),
        new(OficioEditar, "Oficios", "Oficio", "Editar", "Editar oficios en elaboración"),
        new(OficioAnular, "Oficios", "Oficio", "Anular", "Anular oficios"),
        new(OficioRevisar, "Oficios", "Oficio", "Revisar", "Aprobar/devolver oficios en revisión"),
        new(OficioFirmar, "Oficios", "Oficio", "Firmar", "Firmar oficios (emisión)"),
        new(OficioResponder, "Oficios", "Oficio", "Responder", "Registrar respuestas y gestionar plazos"),
        new(SerieEditar, "Oficios", "Serie", "Editar", "Administrar series de numeración"),
        new(TipoEditar, "Oficios", "Tipo", "Editar", "Administrar tipos de oficio"),
        new(Exportar, "Oficios", "Exportar", "Ejecutar", "Exportar reportes de oficios")
    ];
}
