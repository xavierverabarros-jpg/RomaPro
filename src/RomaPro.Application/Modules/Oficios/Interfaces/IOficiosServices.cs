using RomaPro.Application.Common;
using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Application.Modules.Oficios.Interfaces;

public interface IOficioService
{
    Task<PagedResult<OficioDto>> BuscarAsync(OficioFiltro filtro, int pagina, int tamanoPagina);
    Task<OficioDto?> ObtenerAsync(Guid id);
    Task<Result<OficioDto>> CrearAsync(OficioInput input, string usuarioNombre);
    Task<Result<OficioDto>> EditarAsync(Guid id, OficioInput input, Stream? archivo, string? nombreArchivo);
    Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid id);

    // Repositorio documental (versiones de PDF, bitácora e integridad)
    Task<Result<OficioDto>> SubirDocumentoAsync(Guid id, Stream archivo, string nombreArchivo, string usuario);
    Task<Result<OficioDto>> RetirarDocumentoAsync(Guid id, string usuario);
    Task<Result<(byte[] Contenido, string NombreOriginal, string Hash)>> DescargarDocumentoAsync(Guid oficioId, Guid documentoId, bool registrarBitacora = true);
    Task<Result<(bool Integro, string HashActual)>> VerificarIntegridadAsync(Guid oficioId, Guid documentoId);
    Task<IReadOnlyList<DocumentoOficioDto>> DocumentosAsync(Guid oficioId);
    Task<IReadOnlyList<BitacoraOficioDto>> BitacoraAsync(Guid oficioId);

    // Flujo de estados
    Task<Result> EnviarARevisionAsync(Guid id, string usuario);
    Task<Result> AprobarRevisionAsync(Guid id, string usuario, string? observaciones);
    Task<Result> DevolverAsync(Guid id, string usuario, string observaciones);
    Task<Result> FirmarAsync(Guid id, string usuario);
    Task<Result> RegistrarRespuestaAsync(Guid id, string resumen, string usuario);
    Task<Result> AnularAsync(Guid id, string motivo, string usuario);

    /// <summary>Oficios Emitidos con responsable/plazo, vivos (para alertas del panel).</summary>
    Task<IReadOnlyList<Oficio>> PorVencerAsync(int dias);
    /// <summary>Pendientes de respuesta (Emitidos con plazo o sin él).</summary>
    Task<IReadOnlyList<OficioDto>> PendientesRespuestaAsync();
}

public interface IOficiosCatalogoService
{
    Task<IReadOnlyList<SerieDto>> SeriesAsync();
    Task<IReadOnlyList<TipoOficioDto>> TiposAsync();
    Task<Result<SerieDto>> CrearSerieAsync(string nombre, string prefijo, string usuarioNombre);
    Task<Result> EditarSerieAsync(int id, string nombre, string prefijo, string usuarioNombre);
    Task<Result<TipoOficioDto>> CrearTipoAsync(string nombre, string usuarioNombre);
    Task<Result> AnularCatalogoAsync(bool esSerie, int id, string usuarioNombre);
}
