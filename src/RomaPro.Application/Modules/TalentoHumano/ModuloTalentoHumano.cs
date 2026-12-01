using RomaPro.Application.Modules;

namespace RomaPro.Application.Modules.TalentoHumano;

/// <summary>Registro del módulo Talento Humano: permisos y entradas de menú.</summary>
public class ModuloTalentoHumano : IModuloRegistro
{
    public string Codigo => "TalentoHumano";

    public PermissionDefinition[] Permisos => TalentoHumanoPermissions.Catalogo;

    public MenuItemSeed[] ItemsMenu =>
    [
        new("TalentoHumano", "Empleados", "TalentoHumano", "Empleados", "Index", "bi-person-badge", 30, TalentoHumanoPermissions.EmpleadoVer),
        new("TalentoHumano", "Mis solicitudes", "TalentoHumano", "MisSolicitudes", "Index", "bi-card-checklist", 31, TalentoHumanoPermissions.AusenciaCrear),
        new("TalentoHumano", "Aprobaciones pendientes", "TalentoHumano", "Aprobaciones", "PendientesJefatura", "bi-check2-square", 32, TalentoHumanoPermissions.AusenciaAprobar),
        new("TalentoHumano", "Control RRHH", "TalentoHumano", "Aprobaciones", "ControlRrhh", "bi-clipboard-check", 33, TalentoHumanoPermissions.AusenciaControlar),
        new("TalentoHumano", "Alertas TH", "TalentoHumano", "Alertas", "Index", "bi-exclamation-triangle", 34, TalentoHumanoPermissions.ContratoVer)
    ];
}
