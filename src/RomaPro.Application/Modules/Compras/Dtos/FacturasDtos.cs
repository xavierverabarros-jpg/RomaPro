using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Dtos;

public record FacturaOCDto(Guid Id, string Codigo, Guid OrdenCompraId, string OrdenCodigo,
    string ProveedorNombre, string NumeroFactura, DateTime FechaFactura, decimal MontoFacturado,
    string? CondicionPago, string? Observaciones, string Estado,
    decimal? MontoOC, decimal? MontoRecibidoValorizado, decimal? Diferencia,
    string? ComentarioConciliacion, string? ConciliadaPor, DateTime? ConciliadaFecha,
    string? MotivoAnulacion, string? NombreArchivo, long TamanoBytes, DateTime FechaCreacion);

public record FacturaRegistrarInput(Guid OrdenCompraId, string NumeroFactura, DateTime FechaFactura,
    decimal MontoFacturado, string? CondicionPago, string? Observaciones);
