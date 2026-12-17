using System.Security.Cryptography;
using RomaPro.Application.Common.Interfaces;

namespace RomaPro.Infrastructure.Storage;

/// <summary>
/// Storage de archivos FUERA de wwwroot con nombre GUID (nunca input del usuario en la ruta).
/// Defense in depth: whitelist por extensión + validación de magic bytes (tipo real),
/// límite de tamaño, y descarga solo vía controlador autorizado.
/// </summary>
public class FileStorage : IFileStorage
{
    public const long TamanoMaximoBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly Dictionary<string, (string ContentType, byte[][] Firmas)> Whitelist = new(StringComparer.OrdinalIgnoreCase)
    {
        // [ext] = (content type, magic bytes válidos — cualquier coincidencia acepta)
        [".pdf"] = ("application/pdf", [new byte[] { 0x25, 0x50, 0x44, 0x46 }]),                      // %PDF
        [".png"] = ("image/png", [new byte[] { 0x89, 0x50, 0x4E, 0x47 }]),                            // PNG
        [".jpg"] = ("image/jpeg", [new byte[] { 0xFF, 0xD8, 0xFF }]),                                 // JPEG
        [".jpeg"] = ("image/jpeg", [new byte[] { 0xFF, 0xD8, 0xFF }]),
        [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [new byte[] { 0x50, 0x4B, 0x03, 0x04 }]),                                                 // ZIP (OOXML)
        [".xlsx"] = ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [new byte[] { 0x50, 0x4B, 0x03, 0x04 }])
    };

    private readonly string _raiz;

    public FileStorage(string raiz) => _raiz = raiz; // p.ej. <contentRoot>/App_Data/documentos

    public async Task<string> GuardarAsync(Guid carpeta, string nombreArchivoOriginal, Stream contenido)
    {
        ArgumentNullException.ThrowIfNull(contenido);

        if (contenido.Length > TamanoMaximoBytes)
            throw new InvalidOperationException($"El archivo excede el máximo de {TamanoMaximoBytes / 1024 / 1024} MB.");

        var ext = Path.GetExtension(nombreArchivoOriginal);
        if (string.IsNullOrEmpty(ext) || !Whitelist.TryGetValue(ext, out var info))
            throw new InvalidOperationException($"Tipo de archivo no permitido: '{ext}'. Permitidos: pdf, png, jpg, jpeg, docx, xlsx.");

        // Magic bytes: el tipo real debe coincidir, no solo la extensión
        using var ms = new MemoryStream();
        await contenido.CopyToAsync(ms);
        var bytes = ms.ToArray();
        if (!info.Firmas.Any(f => bytes.Length >= f.Length && bytes.Take(f.Length).SequenceEqual(f)))
            throw new InvalidOperationException("El contenido del archivo no corresponde a un formato válido.");

        // Ruta construida solo con GUID: imposible path traversal
        var dir = Path.Combine(_raiz, carpeta.ToString("N"));
        Directory.CreateDirectory(dir);
        var ruta = Path.Combine(dir, $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}");
        await File.WriteAllBytesAsync(ruta, bytes);

        // Devuelve ruta relativa a la raíz
        return Path.GetRelativePath(_raiz, ruta);
    }

    public async Task<(byte[] Contenido, string ContentType)> LeerAsync(string rutaRelativa)
    {
        // Defense in depth: rechazar cualquier intento de traversal en la ruta almacenada
        var rutaCompleta = Path.GetFullPath(Path.Combine(_raiz, rutaRelativa));
        var raizCompleta = Path.GetFullPath(_raiz);
        if (!rutaCompleta.StartsWith(raizCompleta, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Ruta de archivo inválida.");

        if (!File.Exists(rutaCompleta))
            throw new FileNotFoundException("Archivo no encontrado.");

        var ext = Path.GetExtension(rutaCompleta);
        var contentType = Whitelist.TryGetValue(ext, out var info) ? info.ContentType : "application/octet-stream";
        return (await File.ReadAllBytesAsync(rutaCompleta), contentType);
    }

    public void Eliminar(string rutaRelativa)
    {
        var rutaCompleta = Path.GetFullPath(Path.Combine(_raiz, rutaRelativa));
        var raizCompleta = Path.GetFullPath(_raiz);
        if (!rutaCompleta.StartsWith(raizCompleta, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Ruta de archivo inválida.");
        if (File.Exists(rutaCompleta)) File.Delete(rutaCompleta);
    }

    // ── Repositorio documental (content-addressed, inmutable) ────────────────

    /// <summary>
    /// Guarda el contenido con nombre físico = SHA-256 (content-addressed). Si el
    /// mismo contenido ya existe, no duplica bytes (idempotente). El nombre se
    /// compone como "{hash}.pdf" para conservar el content-type de PDF.
    /// </summary>
    public async Task<(string RutaRelativa, string HashSha256)> GuardarPorHashAsync(Guid carpeta, byte[] contenido)
    {
        var hash = Convert.ToHexString(SHA256.HashData(contenido)).ToLowerInvariant();
        var dir = Path.Combine(_raiz, carpeta.ToString("N"));
        Directory.CreateDirectory(dir);
        var ruta = Path.Combine(dir, $"{hash}.pdf");

        if (!File.Exists(ruta))
            await File.WriteAllBytesAsync(ruta, contenido);

        return (Path.GetRelativePath(_raiz, ruta), hash);
    }

    /// <summary>Lee un archivo previamente guardado por hash.</summary>
    public async Task<byte[]> LeerPorHashAsync(string rutaRelativa)
    {
        var rutaCompleta = Path.GetFullPath(Path.Combine(_raiz, rutaRelativa));
        var raizCompleta = Path.GetFullPath(_raiz);
        if (!rutaCompleta.StartsWith(raizCompleta, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Ruta de archivo inválida.");
        if (!File.Exists(rutaCompleta))
            throw new FileNotFoundException("Archivo no encontrado.");
        return await File.ReadAllBytesAsync(rutaCompleta);
    }

    /// <summary>Calcula el SHA-256 del archivo físico y lo devuelve en hex (verificación de integridad).</summary>
    public async Task<string> HashFisicoAsync(string rutaRelativa)
    {
        var contenido = await LeerPorHashAsync(rutaRelativa);
        return Convert.ToHexString(SHA256.HashData(contenido)).ToLowerInvariant();
    }
}
