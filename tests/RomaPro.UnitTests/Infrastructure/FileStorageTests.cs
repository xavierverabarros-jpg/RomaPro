using RomaPro.Infrastructure.Storage;

namespace RomaPro.UnitTests.Infrastructure;

/// <summary>Defense in depth del storage: whitelist + magic bytes + anti path traversal.</summary>
public class FileStorageTests : IDisposable
{
    private readonly string _raiz = Path.Combine(Path.GetTempPath(), "romapro-tests-" + Guid.NewGuid().ToString("N"));

    private FileStorage Crear() { Directory.CreateDirectory(_raiz); return new FileStorage(_raiz); }

    public void Dispose()
    {
        if (Directory.Exists(_raiz)) Directory.Delete(_raiz, recursive: true);
    }

    [Fact]
    public async Task PdfValido_SeGuarda()
    {
        var storage = Crear();
        var pdf = new MemoryStream("%PDF-1.4 test"u8.ToArray());
        var ruta = await storage.GuardarAsync(Guid.NewGuid(), "documento.pdf", pdf);
        Assert.EndsWith(".pdf", ruta);
    }

    [Fact]
    public async Task ExeRenombradoAPdf_SeRechaza()
    {
        var storage = Crear();
        var falso = new MemoryStream("MZ\x90\x00 binario ejecutable"u8.ToArray());
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.GuardarAsync(Guid.NewGuid(), "falso.pdf", falso));
    }

    [Fact]
    public async Task ExtensionNoPermitida_SeRechaza()
    {
        var storage = Crear();
        var exe = new MemoryStream("MZ\x90\x00"u8.ToArray());
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.GuardarAsync(Guid.NewGuid(), "virus.exe", exe));
    }

    [Fact]
    public async Task ArchivoGrande_SeRechaza()
    {
        var storage = Crear();
        var grande = new MemoryStream(new byte[FileStorage.TamanoMaximoBytes + 1]);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.GuardarAsync(Guid.NewGuid(), "grande.pdf", grande));
    }

    [Fact]
    public async Task PathTraversal_SeBloquea()
    {
        var storage = Crear();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => storage.LeerAsync("../../../../Windows/system32/config"));
    }

    [Fact]
    public async Task RutaFueraDeRaiz_AlLeer_SeBloquea()
    {
        var storage = Crear();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => storage.LeerAsync("..\\..\\secretos.txt"));
    }
}
