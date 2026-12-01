using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Asociados;

/// <summary>
/// Documento físico del expediente del asociado. El archivo se guarda fuera de
/// wwwroot con nombre GUID; RutaAlmacenada nunca incluye input del usuario.
/// </summary>
public class DocumentoAsociado : EntityBase
{
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;

    public int TipoDocumentoId { get; set; }
    public TipoDocumento TipoDocumento { get; set; } = null!;

    public string NombreArchivo { get; set; } = string.Empty;   // nombre original, solo informativo
    public string RutaAlmacenada { get; set; } = string.Empty;  // {asociadoId}/{guid}.ext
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
