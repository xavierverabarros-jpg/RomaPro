using RomaPro.Application.Common;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Interfaces;

public interface IAsociadoService
{
    Task<PagedResult<AsociadoDto>> BuscarAsync(AsociadoFiltro filtro, int pagina, int tamanoPagina);
    Task<AsociadoDto?> ObtenerAsync(Guid id);
    Task<Result<AsociadoDto>> CrearAsync(AsociadoInput input);
    Task<Result<AsociadoDto>> EditarAsync(Guid id, AsociadoInput input);
    Task<Result> AnularAsync(Guid id);
    Task<Result> CambiarEstadoAsync(Guid id, EstadoAsociado nuevoEstado);
}

public interface IDocumentoService
{
    Task<IReadOnlyList<DocumentoDto>> ListarPorAsociadoAsync(Guid asociadoId);
    Task<IReadOnlyList<DocumentoDto>> PorVencerAsync(int dias);
    Task<Result<DocumentoDto>> CargarAsync(Guid asociadoId, int tipoDocumentoId, string nombreArchivo,
        Stream contenido, DateTime? fechaEmision, DateTime? fechaVencimiento, string? observaciones);
    Task<Result> EliminarAsync(Guid documentoId);
    Task<Result> MarcarVerificadoAsync(Guid documentoId);
    Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAsync(Guid documentoId);
}

public interface IHomologacionService
{
    Task<Result<HomologacionDto>> IniciarAsync(Guid asociadoId);
    Task<HomologacionDto?> ObtenerAsync(Guid homologacionId);
    Task<Result> MarcarItemAsync(Guid homologacionId, Guid itemId, bool cumplido, Guid? documentoAsociadoId, string? observaciones);
    /// <summary>Aprobar exige ítems obligatorios cumplidos; activa al asociado.</summary>
    Task<Result> AprobarAsync(Guid homologacionId);
    Task<Result> RechazarAsync(Guid homologacionId, string? observaciones);
    Task<Result> DesecharAsync(Guid homologacionId);
}

public interface IContactoService
{
    Task<IReadOnlyList<ContactoDto>> ListarPorAsociadoAsync(Guid asociadoId);
    Task<Result<ContactoDto>> CrearAsync(Guid asociadoId, ContactoInput input);
    Task<Result<ContactoDto>> EditarAsync(Guid contactoId, ContactoInput input);
    Task<Result> EliminarAsync(Guid contactoId);
    Task<IReadOnlyList<InteraccionDto>> ListarInteraccionesAsync(Guid asociadoId);
    Task<Result> RegistrarInteraccionAsync(Guid asociadoId, InteraccionInput input, string registradaPor);
}

public interface IEvaluacionService
{
    Task<IReadOnlyList<EvaluacionDto>> ListarPorAsociadoAsync(Guid asociadoId);
    Task<Result<EvaluacionDto>> CrearAsync(Guid asociadoId, EvaluacionInput input, string evaluadoPor);
}
