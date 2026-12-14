using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Application.Modules.Inventarios.Dtos;

public record ArticuloDto(
    Guid Id, string Codigo, string Nombre, int CategoriaId, string Categoria,
    int UnidadMedidaId, string UnidadMedida, decimal StockMinimo, decimal? PrecioReferencia,
    bool Activo, string? ImagenNombre, long? ImagenTamano, decimal StockActual);

public record ArticuloInput(string Codigo, string Nombre, int CategoriaId, int UnidadMedidaId,
    decimal StockMinimo, decimal? PrecioReferencia);

public record ArticuloFiltro(string? Texto, int? CategoriaId, bool? Activo);

public record BodegaDto(Guid Id, string Nombre, string? Direccion, bool EsPrincipal,
    IReadOnlyList<BodegaUbicacionDto> Ubicaciones);

public record BodegaUbicacionDto(Guid Id, string Codigo, string? Pasillo, string? Estante, string? Nivel, string? Descripcion);

public record BodegaInput(string Nombre, string? Direccion, IReadOnlyList<BodegaUbicacionInput> Ubicaciones);

public record BodegaUbicacionInput(string Codigo, string? Pasillo, string? Estante, string? Nivel, string? Descripcion);

public record MovimientoDto(
    Guid Id, string Codigo, string Tipo, Guid ArticuloId, string Articulo,
    Guid BodegaId, string Bodega, Guid? BodegaDestinoId, string? BodegaDestino,
    decimal Cantidad, decimal? CostoUnitario, string? DocumentoOrigen,
    string? Observaciones, string RegistradoPor, DateTime Fecha,
    string? Lote, string? NumeroSerie, DateTime? FechaVencimiento, Guid? ConteoFisicoId);

public record MovimientoInput(TipoMovimientoInventario Tipo, Guid ArticuloId, Guid BodegaId,
    Guid? BodegaDestinoId, decimal Cantidad, decimal? CostoUnitario,
    string? DocumentoOrigen, string? Observaciones,
    string? Lote = null, string? NumeroSerie = null, DateTime? FechaVencimiento = null);

public record MovimientoFiltro(string? Texto, Guid? ArticuloId, Guid? BodegaId,
    TipoMovimientoInventario? Tipo, DateTime? Desde, DateTime? Hasta);

public record KardexLineaDto(DateTime Fecha, string Tipo, string CodigoMovimiento,
    decimal Entrada, decimal Salida, decimal CostoUnitario, decimal CostoTotal,
    decimal SaldoCantidad, decimal SaldoValor, decimal CostoPromedio, string? DocumentoOrigen,
    string? Lote = null, string? NumeroSerie = null, DateTime? FechaVencimiento = null);

public record StockFilaDto(Guid ArticuloId, string Codigo, string Articulo, string UnidadMedida,
    Guid? BodegaId, string? Bodega, decimal Stock, decimal CostoPromedio, decimal Valorizado);

// ── Conteos físicos ─────────────────────────────────────────────────────────

public record ConteoFisicoDto(Guid Id, string Codigo, Guid BodegaId, string Bodega,
    string Estado, string? CerradoPor, DateTime? CerradoFecha, string? MotivoAnulacion,
    string? Observaciones, int TotalLineas, int Contadas, int ConDiferencia,
    DateTime FechaCreacion,
    IReadOnlyList<ConteoLineaDto> Lineas);

public record ConteoLineaDto(Guid Id, Guid ArticuloId, string ArticuloCodigo, string Articulo,
    decimal CantidadSistema, decimal? CantidadFisica, decimal? Diferencia, string? Observaciones);

/// <summary>Abrir conteo: bodega y opción de cargar solo artículos con stock o todos los activos.</summary>
public record ConteoAbrirInput(Guid BodegaId, string? Observaciones, bool SoloConStock);

/// <summary>Registrar conteo de una línea.</summary>
public record ConteoContarInput(decimal CantidadFisica, string? Observaciones);

/// <summary>Fila de stock agrupado por lote (trazabilidad; solo artículos con lote).</summary>
public record StockLoteDto(Guid ArticuloId, string Codigo, string Articulo, Guid BodegaId, string Bodega,
    string Lote, DateTime? FechaVencimiento, decimal Stock, string? PorVencer);
