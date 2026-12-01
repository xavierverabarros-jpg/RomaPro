using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Services;

/// <summary>Espejo de DocumentoService de Asociados para el expediente del empleado.</summary>
public class DocumentoEmpleadoService(
    IRepository<DocumentoEmpleado> documentos,
    ICatalogoRepository<TipoDocumentoEmpleado> tiposDocumento,
    IRepository<Empleado> empleados,
    IDocumentoEmpleadoRepository documentosRepo,
    IFileStorage storage,
    IUnitOfWork uow,
    TimeProvider time) : IDocumentoEmpleadoService
{
    public async Task<IReadOnlyList<DocumentoEmpleadoDto>> ListarPorEmpleadoAsync(Guid empleadoId)
    {
        var lista = await documentos.ListarAsync(d => d.EmpleadoId == empleadoId, d => d.TipoDocumento);
        var ahora = time.GetUtcNow().UtcDateTime;
        return lista.OrderBy(d => d.TipoDocumento.Nombre).Select(d => Mapear(d, ahora)).ToList();
    }

    public async Task<IReadOnlyList<DocumentoEmpleadoDto>> PorVencerAsync(int dias)
    {
        var lista = await documentosRepo.PorVencerAsync(dias);
        var ahora = time.GetUtcNow().UtcDateTime;
        return lista.Select(d => Mapear(d, ahora)).ToList();
    }

    public async Task<Result<DocumentoEmpleadoDto>> CargarAsync(Guid empleadoId, int tipoDocumentoId, string nombreArchivo,
        Stream contenido, DateTime? fechaEmision, DateTime? fechaVencimiento, string? observaciones)
    {
        var empleado = await empleados.ObtenerPorIdAsync(empleadoId);
        if (empleado is null) return Result<DocumentoEmpleadoDto>.Fallar("Empleado no encontrado.");

        var tipo = await tiposDocumento.ObtenerPorIdAsync(tipoDocumentoId);
        if (tipo is null) return Result<DocumentoEmpleadoDto>.Fallar("Tipo de documento inválido.");
        if (tipo.ExigeVencimiento && fechaVencimiento is null)
            return Result<DocumentoEmpleadoDto>.Fallar($"El tipo '{tipo.Nombre}' exige fecha de vencimiento.");

        string ruta;
        try
        {
            ruta = await storage.GuardarAsync(empleadoId, nombreArchivo, contenido);
        }
        catch (InvalidOperationException ex)
        {
            return Result<DocumentoEmpleadoDto>.Fallar(ex.Message);
        }
        catch (ArgumentException)
        {
            return Result<DocumentoEmpleadoDto>.Fallar("Archivo inválido.");
        }

        var documento = new DocumentoEmpleado
        {
            EmpleadoId = empleadoId,
            TipoDocumentoId = tipoDocumentoId,
            NombreArchivo = Sanitizar(nombreArchivo),
            RutaAlmacenada = ruta,
            TamanoBytes = contenido.Length,
            FechaEmision = fechaEmision,
            FechaVencimiento = fechaVencimiento,
            Observaciones = observaciones?.Length > 500 ? observaciones[..500] : observaciones
        };
        await documentos.AgregarAsync(documento);
        await uow.GuardarCambiosAsync();
        return Result<DocumentoEmpleadoDto>.Ok(Mapear(documento, time.GetUtcNow().UtcDateTime));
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

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAsync(Guid documentoId)
    {
        var documento = await documentos.ObtenerPorIdAsync(documentoId, d => d.Empleado);
        if (documento is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(documento.RutaAlmacenada);
        return (contenido, contentType, documento.NombreArchivo);
    }

    private static string Sanitizar(string nombre)
    {
        var seguro = Path.GetFileName(nombre.Replace('\0', ' '));
        return seguro.Length > 260 ? seguro[..260] : seguro;
    }

    public static DocumentoEmpleadoDto Mapear(DocumentoEmpleado d, DateTime ahora) => new(
        d.Id, d.EmpleadoId, d.TipoDocumento.Nombre, d.NombreArchivo, d.TamanoBytes,
        d.FechaEmision, d.FechaVencimiento, d.EstaVencido(ahora), d.PorVencer(ahora, 30),
        d.Observaciones);
}
