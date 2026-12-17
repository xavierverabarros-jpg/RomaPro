using RomaPro.Domain.Entities.Oficios;
using RomaPro.Infrastructure.Oficios;

namespace RomaPro.UnitTests.Infrastructure;

/// <summary>
/// Pruebas del verificador de firmas PDF (casos negativos: sin firma, no-PDF).
/// La verificación positiva end-to-end se validó con un PDF firmado por openssl
/// (PKCS#7 detached adobe-style) y confirmada con openssl smime -verify.
/// </summary>
public class PdfFirmaVerifierTests
{
    private readonly PdfFirmaVerifier _verifier = new();

    [Fact]
    public void PdfSinFirma_DevuelveSinFirma()
    {
        var pdf = System.Text.Encoding.ASCII.GetBytes(
            "%PDF-1.4\n1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF");
        var r = _verifier.Verificar(pdf);
        Assert.Equal(EstadoFirmaPdf.SinFirma, r.Estado);
        Assert.Null(r.Firmante);
    }

    [Fact]
    public void NoPdf_DevuelveInvalida()
    {
        var r = _verifier.Verificar(new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 });
        Assert.Equal(EstadoFirmaPdf.FirmaInvalida, r.Estado);
    }

    [Fact]
    public void PdfTruncadoConFirma_DevuelveInvalida()
    {
        // estructura con /ByteRange pero hex corrupto: firma no decodificable
        var pdf = System.Text.Encoding.ASCII.GetBytes(
            "%PDF-1.4\n6 0 obj << /ByteRange [0 10 20 30] /Contents <ZZZZ> >> endobj\n%%EOF");
        var r = _verifier.Verificar(pdf);
        Assert.Equal(EstadoFirmaPdf.FirmaInvalida, r.Estado);
    }
}
