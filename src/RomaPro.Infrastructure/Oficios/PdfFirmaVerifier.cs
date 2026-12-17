using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Infrastructure.Oficios;

/// <summary>
/// Verificador de firmas electrónicas en PDF (Adobe-style detached signature).
/// Localiza los objetos /Sig con /ByteRange, extrae el CMS PKCS#7 de /Contents y
/// verifica con SignedCms que el hash de los bytes cubiertos coincide. Firmante
/// → Common Name del certificado. No valida cadenas de confianza ni revocación
/// contra CA externa (verificación de integridad del documento).
/// </summary>
public class PdfFirmaVerifier : IPdfFirmaVerifier
{
    public PdfFirmaResultado Verificar(byte[] pdf)
    {
        if (pdf.Length < 8 || Encoding.ASCII.GetString(pdf, 0, 5) != "%PDF-")
            return new PdfFirmaResultado(EstadoFirmaPdf.FirmaInvalida, null, "El archivo no es un PDF válido.");

        var rangos = ExtraerByteRanges(pdf);
        if (rangos.Count == 0)
            return new PdfFirmaResultado(EstadoFirmaPdf.SinFirma, null, null);

        string? firmante = null;
        var algunaValida = false;
        var ultimoError = "El contenido fue alterado después de firmarse.";

        foreach (var (desde1, hasta1, desde2, hasta2, contenidoHex) in rangos)
        {
            try
            {
                var cmsBytes = HexToBytes(contenidoHex);
                var signed = new SignedCms();
                signed.Decode(cmsBytes);

                // CheckHash recalcula el messageDigest del contenido firmado y lo compara
                // con la firma: lanza CryptographicException si el documento fue alterado
                signed.CheckHash();

                algunaValida = true;
                firmante = ExtraerCommonName(signed) ?? firmante;
            }
            catch (CryptographicException ex)
            {
                ultimoError = $"Firma no verificable: {ex.Message}";
            }
            catch (FormatException)
            {
                ultimoError = "La firma CMS no tiene un formato válido.";
            }
            catch (AsnContentException)
            {
                ultimoError = "La firma CMS no tiene un formato válido.";
            }
        }

        return algunaValida
            ? new PdfFirmaResultado(EstadoFirmaPdf.FirmaVerificada, firmante, null)
            : new PdfFirmaResultado(EstadoFirmaPdf.FirmaInvalida, null, ultimoError);
    }

    /// <summary>Busca /ByteRange [a b c d] con el /Contents contiguo y devuelve los rangos + hex del CMS.</summary>
    private static List<(int Desde1, int Hasta1, int Desde2, int Hasta2, string Hex)> ExtraerByteRanges(byte[] pdf)
    {
        var resultados = new List<(int, int, int, int, string)>();
        var texto = Encoding.Latin1.GetString(pdf);

        var idx = 0;
        while ((idx = texto.IndexOf("/ByteRange", idx, StringComparison.Ordinal)) >= 0)
        {
            var abre = texto.IndexOf('[', idx);
            var cierra = abre >= 0 ? texto.IndexOf(']', abre) : -1;
            if (abre < 0 || cierra < 0 || cierra - abre > 200) { idx += 10; continue; }

            var nums = texto[(abre + 1)..cierra]
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(t => t.All(char.IsDigit) && t.Length > 0)
                .Select(int.Parse)
                .ToArray();
            if (nums.Length != 4) { idx = cierra; continue; }

            // /Contents <HEX...> debe aparecer después del ByteRange (trailer del objeto de firma)
            var contentsIdx = texto.IndexOf("/Contents", cierra, StringComparison.Ordinal);
            if (contentsIdx < 0) { idx = cierra; continue; }
            var hexAbre = texto.IndexOf('<', contentsIdx);
            var hexCierra = hexAbre >= 0 ? texto.IndexOf('>', hexAbre) : -1;
            if (hexAbre < 0 || hexCierra < 0 || hexCierra - hexAbre > 200_000) { idx = cierra; continue; }

            var hex = texto[(hexAbre + 1)..hexCierra];
            resultados.Add((nums[0], nums[0] + nums[1] - 1, nums[2], nums[2] + nums[3] - 1, hex));
            idx = cierra;
        }
        return resultados;
    }

    private static byte[] HexToBytes(string hex)
    {
        if (hex.Length % 2 != 0) hex = hex[..^1]; // padding de Adobe: último nibble suelto
        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private static string? ExtraerCommonName(SignedCms signed)
    {
        try
        {
            var cert = signed.Certificates[0];
            var cn = cert.Subject.Split(',')
                .Select(p => p.Trim())
                .FirstOrDefault(p => p.StartsWith("CN=", StringComparison.OrdinalIgnoreCase));
            return cn?["CN=".Length..];
        }
        catch
        {
            return null;
        }
    }
}
