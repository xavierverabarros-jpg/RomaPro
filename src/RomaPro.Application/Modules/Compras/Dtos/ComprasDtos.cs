using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Dtos;

public record RequisicionDto(
    Guid Id, string Codigo, int AreaId, string Area,
    Guid? AsociadoId, string? ProveedorNombre, string SolicitantePor, string SolicitanteUsuarioId,
    DateTime FechaRequerida, string Justificacion, decimal MontoTotal, string Estado,
    int NivelActual, int? RechazadaEnNivel, string? MotivoRechazo,
    string? NombreArchivo, long TamanoBytes,
    string? AprobadaPorNivel1Por, DateTime? AprobadaPorNivel1Fecha,
    string? AprobadaPorNivel2Por, DateTime? AprobadaPorNivel2Fecha,
    string? AprobadaPorNivel3Por, DateTime? AprobadaPorNivel3Fecha,
    IReadOnlyList<RequisicionItemDto> Items);

public record RequisicionItemDto(Guid Id, string Descripcion, decimal Cantidad,
    decimal PrecioUnitarioEstimado, decimal Subtotal, int Orden);

public record RequisicionItemInput(string Descripcion, decimal Cantidad, decimal PrecioUnitarioEstimado, Guid? ArticuloId = null);

public record RequisicionInput(Guid? AsociadoId, DateTime FechaRequerida, string Justificacion,
    IReadOnlyList<RequisicionItemInput> Items);

public record RequisicionFiltro(string? Texto, Guid? AsociadoId, EstadoRequisicion? Estado, int? AreaId);

public record OrdenCompraDto(
    Guid Id, string Codigo, Guid RequisicionId, string RequisicionCodigo,
    Guid AsociadoId, string ProveedorNombre, DateTime FechaOrden, decimal MontoTotal,
    string Estado, string? Observaciones,
    string? EnviadaPor, DateTime? EnviadaFecha,
    string? RecibidaPor, DateTime? RecibidaFecha,
    string? AnuladaPor, string? MotivoAnulacion);

public record OrdenCompraInput(Guid RequisicionId, Guid AsociadoId, DateTime FechaOrden, string? Observaciones);

public record OrdenFiltro(string? Texto, Guid? AsociadoId, EstadoOrdenCompra? Estado);

public record OrdenPorEstadoDto(string Estado, int Cantidad, decimal MontoAcumulado);
