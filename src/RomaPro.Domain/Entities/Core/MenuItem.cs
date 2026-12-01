namespace RomaPro.Domain.Entities.Core;

/// <summary>
/// Entrada de menú del shell de navegación. Se muestra solo si el usuario
/// cumple PermisoRequerido (validado con IPermissionChecker, no desde la cookie).
/// </summary>
public class MenuItem
{
    public int Id { get; set; }
    public string Modulo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string? Area { get; set; }
    public string Controlador { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? IconoCss { get; set; }
    public int Orden { get; set; }
    /// <summary>Código "Modulo.Pantalla.Accion" requerido para ver la entrada.</summary>
    public string PermisoRequerido { get; set; } = string.Empty;
    public int? PadreId { get; set; }
    public MenuItem? Padre { get; set; }
    public bool Activo { get; set; } = true;
}
