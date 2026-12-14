using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Domain.Entities.Inventarios;
namespace RomaPro.Application.Modules.Inventarios.Interfaces;

public interface IArticuloRepository
{
    Task<Articulo?> ObtenerFichaAsync(Guid id);
    Task<(IReadOnlyList<Articulo> Items, int Total)> BuscarAsync(ArticuloFiltro filtro, int pagina, int tamanoPagina);
    Task<bool> ExisteCodigoAsync(string codigo, Guid? excluyendoId = null);
    Task<string> SiguienteCodigoAsync();
    Task<IReadOnlyList<Articulo>> ActivosAsync();
}

public interface IBodegaRepository
{
    Task<Bodega?> ObtenerConUbicacionesAsync(Guid id);
    Task<(IReadOnlyList<Bodega> Items, int Total)> BuscarAsync(int pagina, int tamanoPagina);
    Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId = null);
    Task<Bodega?> PrincipalAsync();
    Task<IReadOnlyList<Bodega>> ActivasAsync();
}

public interface IMovimientoInventarioRepository
{
    Task<(IReadOnlyList<MovimientoInventario> Items, int Total)> BuscarAsync(MovimientoFiltro filtro, int pagina, int tamanoPagina);
    Task<string> SiguienteCodigoAsync();
    /// <summary>Última línea del kardex para (artículo, bodega) — fuente del CPP vigente.</summary>
    Task<KardexLinea?> UltimaLineaAsync(Guid articuloId, Guid bodegaId);
    /// <summary>Stock actual calculado sobre kardex (SUM entradas − SUM salidas).</summary>
    Task<decimal> StockAsync(Guid articuloId, Guid bodegaId);
    /// <summary>Idempotencia del ingreso automático desde OC.</summary>
    Task<bool> ExisteMovimientoPorOrdenAsync(Guid ordenCompraId);
    /// <summary>Idempotencia del egreso automático desde Mantenimiento.</summary>
    Task<bool> ExisteMovimientoPorOrdenTrabajoAsync(Guid ordenTrabajoId);
    /// <summary>Costo ya aplicado (Σ KardexLineas.CostoTotal de movimientos de esa OT) — para reintentos.</summary>
    Task<decimal> CostoConsumidoPorOrdenTrabajoAsync(Guid ordenTrabajoId);
    /// <summary>Registra el movimiento y su línea de kardex (un solo cambio; el caller guarda).</summary>
    Task AgregarDirectoAsync(Domain.Entities.Inventarios.MovimientoInventario movimiento, Domain.Entities.Inventarios.KardexLinea linea);
    Task<(IReadOnlyList<KardexLinea> Lineas, int Total)> KardexAsync(Guid articuloId, Guid? bodegaId, DateTime? desde, DateTime? hasta, int pagina, int tamanoPagina);
    Task<IReadOnlyList<StockFilaDto>> StockPorBodegaAsync(Guid? bodegaId);
    /// <summary>Stock agrupado por lote (solo líneas con Lote registrado).</summary>
    Task<IReadOnlyList<StockLoteDto>> StockPorLoteAsync(Guid? articuloId, Guid? bodegaId);
}

public interface IConteoFisicoRepository
{
    Task<ConteoFisico?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<ConteoFisico> Items, int Total)> BuscarAsync(int pagina, int tamanoPagina, string? estado = null);
    Task<string> SiguienteCodigoAsync();
    /// <summary>¿Ya se generaron los ajustes de este conteo? (idempotencia del cierre).</summary>
    Task<bool> TieneAjustesAsync(Guid conteoId);
}
