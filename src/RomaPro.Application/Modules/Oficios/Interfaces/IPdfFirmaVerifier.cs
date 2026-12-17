using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Application.Modules.Oficios.Interfaces;

/// <summary>Resultado de la inspección de un PDF subido.</summary>
public record PdfFirmaResultado(EstadoFirmaPdf Estado, string? Firmante, string? Error);

/// <summary>
/// Verificación de firma electrónica en PDFs (adobe-style: /Sig con /ByteRange y
/// CMS PKCS#7). Comprueba criptográficamente que los bytes del documento que cubre
/// el ByteRange no fueron alterados después de firmarse.
/// </summary>
public interface IPdfFirmaVerifier
{
    /// <summary>
    /// Analiza el PDF: SinFirma si no tiene firmas, FirmaVerificada si al menos una
    /// firma cubre TODO el documento y valida criptográficamente, FirmaInvalida si
    /// hay firmas pero ninguna válida (contenido alterado o firma corrupta).
    /// </summary>
    PdfFirmaResultado Verificar(byte[] pdf);
}
