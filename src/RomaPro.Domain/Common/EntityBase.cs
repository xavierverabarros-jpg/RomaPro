namespace RomaPro.Domain.Common;

/// <summary>
/// Contrato de auditoría para todas las entidades de negocio.
/// El soft-delete (Anulado) conserva el registro con trazabilidad de quién/cuándo.
/// </summary>
public interface IBaseEntity
{
    Guid Id { get; set; }
    string? CreadoPor { get; set; }
    DateTime FechaCreacion { get; set; }
    string? ModificadoPor { get; set; }
    DateTime? FechaModificacion { get; set; }
    bool Anulado { get; set; }
    string? AnuladoPor { get; set; }
    DateTime? FechaAnulacion { get; set; }
}

public abstract class EntityBase : IBaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? CreadoPor { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string? ModificadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public bool Anulado { get; set; }
    public string? AnuladoPor { get; set; }
    public DateTime? FechaAnulacion { get; set; }
}
