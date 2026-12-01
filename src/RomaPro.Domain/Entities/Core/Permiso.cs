namespace RomaPro.Domain.Entities.Core;

/// <summary>
/// Permiso del catálogo RBAC con código claim-style "Modulo.Pantalla.Accion".
/// El catálogo se sincroniza desde código (Seeder); la UI solo edita asignaciones RolPermiso.
/// </summary>
public class Permiso
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string Pantalla { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public ICollection<RolPermiso> Roles { get; set; } = new List<RolPermiso>();
}

/// <summary>Asignación N:M entre roles de Identity y permisos del catálogo.</summary>
public class RolPermiso
{
    public string RolId { get; set; } = string.Empty;
    public int PermisoId { get; set; }
    public Permiso Permiso { get; set; } = null!;
}
