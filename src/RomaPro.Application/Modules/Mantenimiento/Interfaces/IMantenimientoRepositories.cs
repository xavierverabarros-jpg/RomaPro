using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Application.Modules.Mantenimiento.Dtos;

namespace RomaPro.Application.Modules.Mantenimiento.Interfaces;

public interface IActivoRepository
{
    Task<Activo?> ObtenerFichaAsync(Guid id);
    Task<(IReadOnlyList<Activo> Items, int Total)> BuscarAsync(ActivoFiltro filtro, int pagina, int tamanoPagina);
    Task<bool> ExisteCodigoAsync(string codigo, Guid? excluyendoId = null);
    Task<string> SiguienteCodigoAsync();
    /// <summary>Activos para selectores (Activo=true, Estado != Baja).</summary>
    Task<IReadOnlyList<Activo>> OperativosAsync();
    /// <summary>OT Abierta/EnProceso → no anular el activo.</summary>
    Task<bool> TieneOrdenesVivasAsync(Guid activoId);
}

public interface IOrdenTrabajoRepository
{
    Task<OrdenDeTrabajo?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<OrdenDeTrabajo> Items, int Total)> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina);
    Task<string> SiguienteCodigoAsync();
    Task<IReadOnlyList<OrdenDeTrabajo>> EnRangoAsync(DateTime desde, DateTime hasta);
    /// <summary>OTs EnProceso de un activo (para devolverlo a Operativo solo si no hay más).</summary>
    Task<bool> TieneEnProcesoAsync(Guid activoId);
}

public interface IPlanPreventivoRepository
{
    Task<PlanPreventivo?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<PlanPreventivo> Items, int Total)> BuscarAsync(int pagina, int tamanoPagina, bool? vigente = null);
    /// <summary>Planes Vigentes con ProximaGeneracion <= hoy.</summary>
    Task<IReadOnlyList<PlanPreventivo>> VencidosAsync(DateTime hoy);
    Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId = null);
}
