using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.Asociados;

public static class AsociadosPermissions
{
    public const string Prefijo = "Asociados.";

    public const string Acceder = "Asociados.Acceder";
    public const string AsociadoVer = "Asociados.Asociado.Ver";
    public const string AsociadoCrear = "Asociados.Asociado.Crear";
    public const string AsociadoEditar = "Asociados.Asociado.Editar";
    public const string AsociadoAnular = "Asociados.Asociado.Anular";
    public const string DocumentoVer = "Asociados.Documento.Ver";
    public const string DocumentoCargar = "Asociados.Documento.Cargar";
    public const string HomologacionEjecutar = "Asociados.Homologacion.Ejecutar";
    public const string ContactoVer = "Asociados.Contacto.Ver";
    public const string ContactoEditar = "Asociados.Contacto.Editar";
    public const string EvaluacionVer = "Asociados.Evaluacion.Ver";
    public const string EvaluacionCrear = "Asociados.Evaluacion.Crear";
    public const string Exportar = "Asociados.Exportar";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "Asociados", "Módulo", "Acceder", "Acceder al módulo de Asociados"),
        new(AsociadoVer, "Asociados", "Asociado", "Ver", "Ver directorio y ficha de asociados"),
        new(AsociadoCrear, "Asociados", "Asociado", "Crear", "Registrar asociados"),
        new(AsociadoEditar, "Asociados", "Asociado", "Editar", "Editar ficha de asociados"),
        new(AsociadoAnular, "Asociados", "Asociado", "Anular", "Anular asociados"),
        new(DocumentoVer, "Asociados", "Documento", "Ver", "Ver y descargar documentos del expediente"),
        new(DocumentoCargar, "Asociados", "Documento", "Cargar", "Cargar y eliminar documentos"),
        new(HomologacionEjecutar, "Asociados", "Homologacion", "Ejecutar", "Ejecutar y aprobar homologaciones"),
        new(ContactoVer, "Asociados", "Contacto", "Ver", "Ver contactos e interacciones"),
        new(ContactoEditar, "Asociados", "Contacto", "Editar", "Administrar contactos e interacciones"),
        new(EvaluacionVer, "Asociados", "Evaluacion", "Ver", "Ver evaluaciones de proveedores"),
        new(EvaluacionCrear, "Asociados", "Evaluacion", "Crear", "Registrar evaluaciones"),
        new(Exportar, "Asociados", "Exportar", "Ejecutar", "Exportar listados a Excel/PDF")
    ];
}
