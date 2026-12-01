namespace RomaPro.Application.Modules;

/// <summary>Definición declarativa de un permiso del catálogo RBAC.</summary>
public sealed record PermissionDefinition(string Codigo, string Modulo, string Pantalla, string Accion, string Descripcion);

/// <summary>Entrada de menú a sembrar por un módulo.</summary>
public sealed record MenuItemSeed(string Modulo, string Titulo, string? Area, string Controlador, string Accion, string? IconoCss, int Orden, string PermisoRequerido);

/// <summary>
/// Contrato de extensibilidad: agregar un módulo a la plataforma = implementar esta
/// interfaz + registrarla en DI. El seeder sincroniza permisos y menú. La configuración
/// EF y la siembra de catálogos de cada módulo viven en Infrastructure.
/// </summary>
public interface IModuloRegistro
{
    string Codigo { get; }
    PermissionDefinition[] Permisos { get; }
    MenuItemSeed[] ItemsMenu { get; }
}
