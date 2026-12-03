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
    string? Observaciones, string RegistradoPor, DateTime Fecha);

public record MovimientoInput(TipoMovimientoInventario Tipo, Guid ArticuloId, Guid BodegaId,
    Guid? BodegaDestinoId, decimal Cantidad, decimal? CostoUnitario,
    string? DocumentoOrigen, string? Observaciones);

public record MovimientoFiltro(string? Texto, Guid? ArticuloId, Guid? BodegaId,
    TipoMovimientoInventario? Tipo, DateTime? Desde, DateTime? Hasta);

public record KardexLineaDto(DateTime Fecha, string Tipo, string CodigoMovimiento,
    decimal Entrada, decimal Salida, decimal CostoUnitario, decimal CostoTotal,
    decimal SaldoCantidad, decimal SaldoValor, decimal CostoPromedio, string? DocumentoOrigen);

public record StockFilaDto(Guid ArticuloId, string Codigo, string Articulo, string UnidadMedida,
    Guid? BodegaId, string? Bodega, decimal Stock, decimal CostoPromedio, decimal Valorizado);
