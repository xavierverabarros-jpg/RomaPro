using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.TalentoHumano;

public static class TalentoHumanoPermissions
{
    public const string Prefijo = "TalentoHumano.";

    public const string Acceder = "TalentoHumano.Acceder";
    public const string EmpleadoVer = "TalentoHumano.Empleado.Ver";
    public const string EmpleadoCrear = "TalentoHumano.Empleado.Crear";
    public const string EmpleadoEditar = "TalentoHumano.Empleado.Editar";
    public const string EmpleadoAnular = "TalentoHumano.Empleado.Anular";
    public const string ContratoVer = "TalentoHumano.Contrato.Ver";
    public const string ContratoEditar = "TalentoHumano.Contrato.Editar";
    public const string DocumentoVer = "TalentoHumano.Documento.Ver";
    public const string DocumentoCargar = "TalentoHumano.Documento.Cargar";
    public const string AusenciaVer = "TalentoHumano.Ausencia.Ver";
    public const string AusenciaCrear = "TalentoHumano.Ausencia.Crear";
    /// <summary>Jefatura: paso 1 de aprobación (solo su equipo — el servicio valida JefeId).</summary>
    public const string AusenciaAprobar = "TalentoHumano.Ausencia.Aprobar";
    /// <summary>RRHH: paso 2 de aprobación (control definitivo).</summary>
    public const string AusenciaControlar = "TalentoHumano.Ausencia.Controlar";
    public const string SaldoVer = "TalentoHumano.Saldo.Ver";
    public const string Exportar = "TalentoHumano.Exportar";

    public static readonly PermissionDefinition[] Catalogo =
    [
        new(Acceder, "TalentoHumano", "Módulo", "Acceder", "Acceder al módulo de Talento Humano"),
        new(EmpleadoVer, "TalentoHumano", "Empleado", "Ver", "Ver directorio y fichas de empleados"),
        new(EmpleadoCrear, "TalentoHumano", "Empleado", "Crear", "Registrar empleados"),
        new(EmpleadoEditar, "TalentoHumano", "Empleado", "Editar", "Editar empleados y cambiar estado"),
        new(EmpleadoAnular, "TalentoHumano", "Empleado", "Anular", "Anular empleados"),
        new(ContratoVer, "TalentoHumano", "Contrato", "Ver", "Ver contratos y descargar adjuntos"),
        new(ContratoEditar, "TalentoHumano", "Contrato", "Editar", "Administrar contratos"),
        new(DocumentoVer, "TalentoHumano", "Documento", "Ver", "Ver y descargar documentos del expediente"),
        new(DocumentoCargar, "TalentoHumano", "Documento", "Cargar", "Cargar y eliminar documentos"),
        new(AusenciaVer, "TalentoHumano", "Ausencia", "Ver", "Ver historial de solicitudes de ausencia"),
        new(AusenciaCrear, "TalentoHumano", "Ausencia", "Crear", "Crear y gestionar solicitudes propias (autoservicio)"),
        new(AusenciaAprobar, "TalentoHumano", "Ausencia", "Aprobar", "Aprobar solicitudes del equipo a cargo (jefatura)"),
        new(AusenciaControlar, "TalentoHumano", "Ausencia", "Controlar", "Control definitivo de solicitudes (RRHH)"),
        new(SaldoVer, "TalentoHumano", "Saldo", "Ver", "Consultar saldo de vacaciones"),
        new(Exportar, "TalentoHumano", "Exportar", "Ejecutar", "Exportar listados a Excel/PDF")
    ];
}
