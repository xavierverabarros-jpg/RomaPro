using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Services;

public class DocumentoService(
    IRepository<DocumentoAsociado> documentos,
    ICatalogoRepository<TipoDocumento> tiposDocumento,
    IRepository<Asociado> asociados,
    IDocumentoAsociadoRepository documentosRepo,
    IFileStorage storage,
    IUnitOfWork uow,
    TimeProvider time) : IDocumentoService
{
    public async Task<IReadOnlyList<DocumentoDto>> ListarPorAsociadoAsync(Guid asociadoId)
    {
        var lista = await documentos.ListarAsync(d => d.AsociadoId == asociadoId, d => d.TipoDocumento);
        return lista.Select(d => Mapear(d, time.GetUtcNow().UtcDateTime)).ToList();
    }

    public async Task<IReadOnlyList<DocumentoDto>> PorVencerAsync(int dias)
    {
        var lista = await documentosRepo.PorVencerAsync(dias);
        var ahora = time.GetUtcNow().UtcDateTime;
        return lista.Select(d => Mapear(d, ahora)).ToList();
    }

    public async Task<Result<DocumentoDto>> CargarAsync(Guid asociadoId, int tipoDocumentoId, string nombreArchivo,
        Stream contenido, DateTime? fechaEmision, DateTime? fechaVencimiento, string? observaciones)
    {
        var asociado = await asociados.ObtenerPorIdAsync(asociadoId);
        if (asociado is null) return Result<DocumentoDto>.Fallar("Asociado no encontrado.");

        var tipo = await tiposDocumento.ObtenerPorIdAsync(tipoDocumentoId);
        if (tipo is null) return Result<DocumentoDto>.Fallar("Tipo de documento inválido.");
        if (tipo.ExigeVencimiento && fechaVencimiento is null)
            return Result<DocumentoDto>.Fallar($"El tipo '{tipo.Nombre}' exige fecha de vencimiento.");

        string ruta;
        try
        {
            ruta = await storage.GuardarAsync(asociadoId, nombreArchivo, contenido);
        }
        catch (InvalidOperationException ex)
        {
            return Result<DocumentoDto>.Fallar(ex.Message); // whitelist/magic bytes/tamaño
        }
        catch (ArgumentException)
        {
            return Result<DocumentoDto>.Fallar("Archivo inválido.");
        }

        var documento = new DocumentoAsociado
        {
            AsociadoId = asociadoId,
            TipoDocumentoId = tipoDocumentoId,
            // Nombre original sanitizado: solo informativo, nunca se usa para rutas
            NombreArchivo = SanitizarNombre(nombreArchivo),
            RutaAlmacenada = ruta,
            TamanoBytes = contenido.Length,
            FechaEmision = fechaEmision,
            FechaVencimiento = fechaVencimiento,
            Observaciones = Truncar(observaciones, 500)
        };
        await documentos.AgregarAsync(documento);
        await uow.GuardarCambiosAsync();

        return Result<DocumentoDto>.Ok(Mapear(documento, time.GetUtcNow().UtcDateTime));
    }

    public async Task<Result> EliminarAsync(Guid documentoId)
    {
        var documento = await documentos.ObtenerPorIdAsync(documentoId);
        if (documento is null) return Result.Fallar("Documento no encontrado.");
        storage.Eliminar(documento.RutaAlmacenada);
        documento.Anulado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> MarcarVerificadoAsync(Guid documentoId)
    {
        var documento = await documentos.ObtenerPorIdAsync(documentoId);
        if (documento is null) return Result.Fallar("Documento no encontrado.");
        documento.Verificado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAsync(Guid documentoId)
    {
        var documento = await documentos.ObtenerPorIdAsync(documentoId, d => d.Asociado);
        if (documento is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(documento.RutaAlmacenada);
        return (contenido, contentType, documento.NombreArchivo);
    }

    private static string SanitizarNombre(string nombre)
    {
        var nombreSeguro = Path.GetFileName(nombre.Replace('\0', ' ')); // sin rutas
        return nombreSeguro.Length > 260 ? nombreSeguro[..260] : nombreSeguro;
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);

    public static DocumentoDto Mapear(DocumentoAsociado d, DateTime ahora) => new(
        d.Id, d.TipoDocumento.Nombre, d.NombreArchivo, d.TamanoBytes,
        d.FechaEmision, d.FechaVencimiento, d.Verificado,
        d.EstaVencido(ahora), d.PorVencer(ahora, 30), d.Observaciones);
}
