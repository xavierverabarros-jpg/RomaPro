namespace RomaPro.Domain.Entities.Core;

/// <summary>
/// Registro de auditoría inmutable: una fila por operación sobre entidades de negocio.
/// No hereda EntityBase: no se audita a sí mismo ni participa del soft-delete.
/// </summary>
public class AuditLog
{
    public long Id { get; set; }
    public DateTime FechaUtc { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string UsuarioNombre { get; set; } = string.Empty;
    public string? Ip { get; set; }
    public string Entidad { get; set; } = string.Empty;
    public string EntidadId { get; set; } = string.Empty;
    /// <summary>Crear | Modificar | Anular | Eliminar</summary>
    public string Accion { get; set; } = string.Empty;
    /// <summary>JSON con valores originales (solo propiedades modificadas en Modificar).</summary>
    public string? ValoresAntes { get; set; }
    /// <summary>JSON con valores resultantes.</summary>
    public string? ValoresDespues { get; set; }
}
