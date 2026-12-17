using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Application.Modules.Oficios.Interfaces;

public interface IOficioRepository
{
    Task<Oficio?> ObtenerConDetallesAsync(Guid id);
    /// <summary>Agrega un evento de bitácora con estado Added explícito (tracking determinista).</summary>
    void AgregarBitacora(OficioBitacora evento);
    /// <summary>Agrega una versión de documento con estado Added explícito.</summary>
    void AgregarDocumento(OficioDocumento documento);
    Task<(IReadOnlyList<Oficio> Items, int Total)> BuscarAsync(OficioFiltro filtro, int pagina, int tamanoPagina);
    /// <summary>Oficios Emitidos con responsable y plazo (para alertas de vencimiento).</summary>
    Task<IReadOnlyList<Oficio>> EmitidosConPlazoAsync();
    /// <summary>Todos los Emitidos vivos (pendientes de respuesta).</summary>
    Task<IReadOnlyList<Oficio>> EmitidosAsync();
    /// <summary>¿Existe otro oficio vivo con el mismo código?</summary>
    Task<bool> ExisteCodigoAsync(string codigo, Guid? excluyendoId = null);
}

public interface IOficiosCatalogoRepository
{
    Task<IReadOnlyList<SerieOficio>> ListarSeriesAsync();
    Task<SerieOficio?> ObtenerSerieAsync(int id);
    Task<bool> ExisteSerieAsync(string nombre, int? excluyendoId);
    Task AgregarSerieAsync(SerieOficio serie);
    void AnularSerie(SerieOficio serie);
    Task<bool> SerieTieneOficiosAsync(int serieId);

    Task<IReadOnlyList<TipoOficio>> ListarTiposAsync();
    Task<TipoOficio?> ObtenerTipoAsync(int id);
    Task<bool> ExisteTipoAsync(string nombre, int? excluyendoId);
    Task AgregarTipoAsync(TipoOficio tipo);
    void AnularTipo(TipoOficio tipo);
    Task<bool> TipoTieneOficiosAsync(int tipoId);
}
