using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Dtos;

public record RecepcionOCDto(Guid Id, string Codigo, Guid OrdenCompraId, string OrdenCodigo,
    DateTime FechaRecepcion, string? DocumentoProveedor, string? Observaciones,
    string RegistradoPor, Guid? BodegaDestinoId, string? BodegaDestino,
    IReadOnlyList<RecepcionLineaDto> Lineas);

public record RecepcionLineaDto(Guid Id, Guid RequisicionItemId, string Descripcion,
    decimal CantidadPedida, decimal CantidadRecibida, decimal? CostoUnitarioReal, string? Observaciones);

public record RecepcionRegistrarInput(Guid OrdenCompraId, DateTime FechaRecepcion,
    string? DocumentoProveedor, string? Observaciones, Guid? BodegaDestinoId,
    IReadOnlyList<RecepcionLineaInput> Lineas);

public record RecepcionLineaInput(Guid RequisicionItemId, decimal CantidadRecibida, decimal? CostoUnitarioReal);

/// <summary>Estado de recepción de un ítem de OC (para la pantalla de recepción).</summary>
public record ItemPendienteDto(Guid RequisicionItemId, string Descripcion, Guid? ArticuloId,
    decimal CantidadPedida, decimal RecibidoAcumulado, decimal Pendiente, decimal PrecioEstimado);
