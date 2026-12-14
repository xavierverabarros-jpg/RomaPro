using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Dtos;

public record CotizacionDto(Guid Id, Guid RequisicionId, string RequisicionCodigo,
    Guid AsociadoId, string ProveedorNombre, string Estado, DateTime? FechaRespuesta,
    int PlazoEntregaDias, DateTime? VigenciaHasta, string? Observaciones,
    decimal? CostoTotal, bool Adjudicada, string? AdjudicadaPor, DateTime? AdjudicadaFecha,
    IReadOnlyList<CotizacionDetalleDto> Detalles);

public record CotizacionDetalleDto(Guid Id, Guid RequisicionItemId, string Descripcion,
    decimal Cantidad, decimal? PrecioCotizado, decimal? Subtotal);

/// <summary>Solicitar cotización a un proveedor (copia los ítems de la requisición).</summary>
public record CotizacionSolicitarInput(Guid RequisicionId, Guid AsociadoId, string? Observaciones);

/// <summary>Registrar la respuesta completa del proveedor (precios por ítem + condiciones).</summary>
public record CotizacionRespuestaInput(int PlazoEntregaDias, DateTime? VigenciaHasta,
    string? Observaciones, IReadOnlyList<CotizacionPrecioInput> Precios);

public record CotizacionPrecioInput(Guid DetalleId, decimal PrecioCotizado);

/// <summary>Fila del comparativo (una por cotización recibida, ordenada por costo).</summary>
public record ComparativoFilaDto(Guid CotizacionId, Guid AsociadoId, string Proveedor,
    decimal? CostoTotal, int PlazoEntregaDias, DateTime? VigenciaHasta, bool Adjudicada,
    int Faltantes);
