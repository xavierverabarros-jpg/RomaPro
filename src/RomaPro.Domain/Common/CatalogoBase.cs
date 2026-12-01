namespace RomaPro.Domain.Common;

/// <summary>
/// Entidad base para CATÁLOGOS con clave entera compacta (tipos, áreas, cargos,
/// configuraciones). Los registros de negocio usan EntityBase (Guid).
/// Sin navegaciones: solo columnas de auditoría y soft-delete.
/// </summary>
public abstract class CatalogoBase
{
    public int Id { get; set; }
    public string? CreadoPor { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string? ModificadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public bool Anulado { get; set; }
    public string? AnuladoPor { get; set; }
    public DateTime? FechaAnulacion { get; set; }
}
