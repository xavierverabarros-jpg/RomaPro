using RomaPro.Application.Common;
using RomaPro.Application.Modules.Inventarios.Dtos;

namespace RomaPro.Application.Modules.Inventarios.Interfaces;

public interface IArticuloService
{
    Task<PagedResult<ArticuloDto>> BuscarAsync(ArticuloFiltro filtro, int pagina, int tamanoPagina);
    Task<ArticuloDto?> ObtenerAsync(Guid id);
    Task<Result<ArticuloDto>> CrearAsync(ArticuloInput input, string usuarioId);
    Task<Result<ArticuloDto>> EditarAsync(Guid id, ArticuloInput input, string usuarioId);
    Task<Result> CambiarEstadoAsync(Guid id, bool activo, string usuarioId);
    Task<Result> AnularAsync(Guid id, string usuarioId);
    Task<Result> GuardarImagenAsync(Guid id, string nombreArchivo, Stream contenido, string usuarioId);
    Task<Result> EliminarImagenAsync(Guid id, string usuarioId);
    Task<(byte[] Contenido, string ContentType)?> LeerImagenAsync(Guid id);
}

public interface IBodegaService
{
    Task<PagedResult<BodegaDto>> BuscarAsync(int pagina, int tamanoPagina);
    Task<BodegaDto?> ObtenerAsync(Guid id);
    Task<Result<BodegaDto>> CrearAsync(BodegaInput input, string usuarioId);
    Task<Result<BodegaDto>> EditarAsync(Guid id, BodegaInput input, string usuarioId);
}

public interface IMovimientoInventarioService
{
    Task<PagedResult<MovimientoDto>> BuscarAsync(MovimientoFiltro filtro, int pagina, int tamanoPagina);
    Task<Result<MovimientoDto>> RegistrarAsync(MovimientoInput input, string usuarioId);
}

public interface IKardexService
{
    Task<PagedResult<KardexLineaDto>> KardexArticuloAsync(Guid articuloId, Guid? bodegaId, DateTime? desde, DateTime? hasta, int pagina, int tamanoPagina);
    Task<PagedResult<StockFilaDto>> StockPorBodegaAsync(Guid? bodegaId, int pagina, int tamanoPagina);
    /// <summary>Filas de stock valorizado sin paginar (para exportación).</summary>
    Task<IReadOnlyList<StockFilaDto>> FilasStockAsync(Guid? bodegaId);
    Task<byte[]> ExportarStockAsync(Guid? bodegaId);
}

/// <summary>
/// Puerto anti-ciclo: definido en Application, implementado en Infrastructure.
/// Genera el ingreso automático a inventario cuando una OC se marca como Recibida completa.
/// </summary>
public interface IInventarioIntegracionService
{
    /// <summary>Idempotente por OrdenCompraId. Los ítems de la requisición sin ArticuloId se saltan.</summary>
    Task<Result> RegistrarIngresoDesdeOrdenAsync(Guid ordenCompraId, string usuarioId);

    /// <summary>
    /// Idempotente por OrdenTrabajoId. Genera un Egreso por cada repuesto de la OT
    /// (al CPP vigente por artículo+bodega) y devuelve el costo total consumido
    /// para persistirlo en la OT. Reintento seguro.
    /// </summary>
    Task<Result<decimal>> RegistrarEgresosDesdeOrdenTrabajoAsync(Guid ordenTrabajoId, string usuarioId);
}
