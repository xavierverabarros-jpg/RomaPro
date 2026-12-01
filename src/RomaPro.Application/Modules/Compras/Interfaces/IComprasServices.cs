using RomaPro.Application.Common;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Interfaces;

public interface IRequisicionService
{
    Task<PagedResult<RequisicionDto>> BuscarAsync(RequisicionFiltro filtro, int pagina, int tamanoPagina);
    Task<RequisicionDto?> ObtenerAsync(Guid id);
    Task<PagedResult<RequisicionDto>> MisSolicitudesAsync(string usuarioId, int pagina, int tamanoPagina);
    Task<Result<RequisicionDto>> CrearAsync(string usuarioId, RequisicionInput input, bool enviarDirecto);
    Task<Result<RequisicionDto>> EditarAsync(Guid id, string usuarioId, RequisicionInput input);
    Task<Result> EnviarAsync(Guid id, string usuarioId);
    Task<Result> CancelarAsync(Guid id, string usuarioId);
    Task<Result> AdjuntarAsync(Guid id, string usuarioId, string nombreArchivo, Stream contenido);
    Task<Result> EliminarAdjuntoAsync(Guid id, string usuarioId);
    Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid id);
    /// <summary>Cola unida de niveles donde el actor tiene el permiso de aprobación.</summary>
    Task<IReadOnlyList<RequisicionDto>> PendientesDeMisNivelesAsync(string usuarioId);
    Task<Result> AprobarAsync(Guid id, string usuarioId);
    Task<Result> RechazarAsync(Guid id, string usuarioId, string motivo);
}

public interface IOrdenCompraService
{
    Task<PagedResult<OrdenCompraDto>> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina);
    Task<OrdenCompraDto?> ObtenerAsync(Guid id);
    Task<Result<OrdenCompraDto>> EmitirAsync(OrdenCompraInput input, string usuarioId);
    Task<Result> MarcarEnviadaAsync(Guid id, string usuarioId);
    Task<Result> MarcarRecibidaAsync(Guid id, bool parcial, string usuarioId);
    Task<Result> AnularAsync(Guid id, string motivo, string usuarioId);
    Task<IReadOnlyList<OrdenPorEstadoDto>> ResumenPorEstadoAsync();
    Task<IReadOnlyList<OrdenCompraDto>> PorEstadoAsync(EstadoOrdenCompra? estado);
}

/// <summary>Requisiciones Aprobadas sin OC viva + proveedores activos tipo Proveedor (selector de emisión).</summary>
public interface IComprasSelectorService
{
    Task<IReadOnlyList<(Guid Id, string Codigo, decimal MontoTotal)>> RequisicionesAprobadasSinOrdenAsync();
    Task<IReadOnlyList<(Guid Id, string RazonSocial)>> ProveedoresActivosAsync();
    Task<(decimal Nivel1Hasta, decimal Nivel2Hasta)> ObtenerConfiguracionAsync();
}
