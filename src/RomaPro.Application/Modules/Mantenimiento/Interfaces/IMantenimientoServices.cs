using RomaPro.Application.Common;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Domain.Entities.Mantenimiento;

namespace RomaPro.Application.Modules.Mantenimiento.Interfaces;

public interface IActivoService
{
    Task<PagedResult<ActivoDto>> BuscarAsync(ActivoFiltro filtro, int pagina, int tamanoPagina);
    Task<ActivoDto?> ObtenerAsync(Guid id);
    Task<Result<ActivoDto>> CrearAsync(ActivoInput input, string usuarioId);
    Task<Result<ActivoDto>> EditarAsync(Guid id, ActivoInput input, string usuarioId);
    Task<Result> AnularAsync(Guid id, string usuarioId);
    Task<Result> CambiarEstadoAsync(Guid id, EstadoActivo nuevo, string usuarioId);
}

public interface IOrdenTrabajoService
{
    Task<PagedResult<OrdenTrabajoDto>> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina);
    Task<OrdenTrabajoDto?> ObtenerAsync(Guid id);
    Task<Result<OrdenTrabajoDto>> CrearAsync(OrdenTrabajoInput input, string usuarioId);
    Task<Result> EditarAsync(Guid id, OrdenTrabajoInput input, string usuarioId);
    Task<Result> AgregarRepuestoAsync(Guid ordenId, OrdenRepuestoInput input, string usuarioId);
    Task<Result> QuitarRepuestoAsync(Guid ordenId, Guid lineaId, string usuarioId);
    Task<Result> IniciarAsync(Guid id, string usuarioId);
    /// <summary>Valida stock de todas las líneas (todo-o-nada), marca Completada y delega el
    /// egreso a IInventarioIntegracionService. Si el egreso falla la OT queda Completada con
    /// ConsumoRegistrado=false y el reintento es seguro.</summary>
    Task<Result> CompletarAsync(Guid id, CompletarOrdenInput input, string usuarioId);
    Task<Result> CancelarAsync(Guid id, string motivo, string usuarioId);
    /// <summary>Reintento idempotente del egreso a inventario (botón en la ficha).</summary>
    Task<Result> ReintentarConsumoAsync(Guid id, string usuarioId);
}

public interface IPlanPreventivoService
{
    Task<PagedResult<PlanDto>> BuscarAsync(int pagina, int tamanoPagina, bool? vigente = null);
    Task<PlanDto?> ObtenerAsync(Guid id);
    Task<Result<PlanDto>> CrearAsync(PlanInput input, string usuarioId);
    Task<Result> EditarAsync(Guid id, PlanInput input, string usuarioId);
    Task<Result> AnularAsync(Guid id, string usuarioId);
    Task<Result> CambiarVigenciaAsync(Guid id, bool vigente, string usuarioId);
    /// <summary>Botón manual "Generar OTs vencidas". Devuelve cantidad de OTs creadas.</summary>
    Task<Result<int>> GenerarOrdenesVencidasAsync(string usuarioId);
}

public interface IIndicadoresService
{
    Task<IndicadoresDto> ResumenAsync(DateTime desde, DateTime hasta);
    Task<IReadOnlyList<CostoActivoDto>> CostosPorActivoAsync(DateTime desde, DateTime hasta);
}
