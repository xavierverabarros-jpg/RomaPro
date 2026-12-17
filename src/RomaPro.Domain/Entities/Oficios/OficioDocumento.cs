using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Oficios;

/// <summary>
/// Estado de la firma electrónica de una versión de documento.
/// </summary>
public enum EstadoFirmaPdf
{
    SinFirma = 0,
    FirmaVerificada = 1,
    FirmaInvalida = 2,   // firmado pero el contenido fue alterado tras firmarse (rechazado en subida)
}

/// <summary>
/// Estado del ciclo de vida de una versión de documento del repositorio.
/// </summary>
public enum EstadoDocumentoOficio
{
    Vigente = 0,
    Sustituida = 1,   // reemplazada por una versión posterior (nunca borrada)
    Retirada = 2,     // quitada del oficio en Elaboración (histórico auditado)
}

/// <summary>
/// Versión de documento (solo PDF) adjunta a un oficio. Repositorio documental:
/// inmutable por diseño — cada subida es una versión nueva con su SHA-256; el
/// archivo físico se guarda con nombre = hash (content-addressed), por lo que la
/// integridad es verificable contra el disco. Nunca se borra físicamente.
/// </summary>
public class OficioDocumento : EntityBase
{
    public Guid OficioId { get; set; }
    public Oficio Oficio { get; set; } = null!;

    public int Version { get; set; }                       // 1, 2, 3... por oficio
    public EstadoDocumentoOficio Estado { get; set; } = EstadoDocumentoOficio.Vigente;
    public EstadoFirmaPdf EstadoFirma { get; set; } = EstadoFirmaPdf.SinFirma;
    public string? Firmante { get; set; }                  // Common Name del certificado si se verificó

    public string NombreOriginal { get; set; } = string.Empty;
    public string RutaAlmacenada { get; set; } = string.Empty;   // ruta relativa (nombre físico = hash)
    public string HashSha256 { get; set; } = string.Empty;       // hex, 64 chars
    public long TamanoBytes { get; set; }

    public string SubidoPor { get; set; } = string.Empty;
    public DateTime SubidoFecha { get; set; }

    /// <summary>¿Esta versión está sellada (no admite cambios)?</summary>
    public bool EstaSellada => Estado != EstadoDocumentoOficio.Vigente;
}
