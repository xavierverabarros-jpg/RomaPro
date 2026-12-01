using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.TalentoHumano;

/// <summary>
/// Documento del expediente del empleado (espejo de DocumentoAsociado).
/// Archivo fuera de wwwroot con nombre GUID; la ruta nunca incluye input del usuario.
/// </summary>
public class DocumentoEmpleado : EntityBase
{
    public Guid EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public int TipoDocumentoId { get; set; }
    public TipoDocumentoEmpleado TipoDocumento { get; set; } = null!;

    public string NombreArchivo { get; set; } = string.Empty;
    public string RutaAlmacenada { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }

    public DateTime? FechaEmision { get; set; }
    public DateTime? FechaVencimiento { get; set; }
    public bool Verificado { get; set; }
    public string? VerificadoPor { get; set; }
    public string? Observaciones { get; set; }

    public bool EstaVencido(DateTime hoy) =>
        FechaVencimiento.HasValue && FechaVencimiento.Value.Date < hoy.Date;

    public bool PorVencer(DateTime hoy, int dias) =>
        FechaVencimiento.HasValue && !EstaVencido(hoy)
        && FechaVencimiento.Value.Date <= hoy.Date.AddDays(dias);
}
