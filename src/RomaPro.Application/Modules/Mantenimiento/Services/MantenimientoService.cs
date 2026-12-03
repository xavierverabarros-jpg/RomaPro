using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.Mantenimiento.Services;

/// <summary>Calculadora pura de indicadores (testeable sin BD).</summary>
public static class IndicadoresCalculadora
{
    public static decimal? CumplimientoPlan(int programadas, int completadasATiempo) =>
        programadas == 0 ? null : Math.Round(100m * completadasATiempo / programadas, 1);

    public static decimal? Mttr(IEnumerable<(DateTime Inicio, DateTime Fin)> intervenciones) =>
        intervenciones.Any()
            ? Math.Round((decimal)intervenciones.Average(i => (i.Fin - i.Inicio).TotalHours), 1)
            : null;

    /// <summary>Disponibilidad = 1 − horas en mantenimiento / horas totales del período.</summary>
    public static decimal? Disponibilidad(
        IEnumerable<(DateTime Inicio, DateTime? Fin)> enProceso, DateTime desde, DateTime hasta)
    {
        var horasTotales = (decimal)(hasta - desde).TotalHours;
        if (horasTotales <= 0) return null;
        var horasMantenimiento = enProceso.Sum(i =>
        {
            var fin = (i.Fin ?? hasta) > hasta ? hasta : i.Fin ?? hasta;
            var inicio = i.Inicio < desde ? desde : i.Inicio;
            return (decimal)Math.Max(0, (fin - inicio).TotalHours);
        });
        return Math.Round(100m * (1 - horasMantenimiento / horasTotales), 1);
    }
}

public class IndicadoresService(
    IOrdenTrabajoRepository ordenes,
    IUnitOfWork uow) : IIndicadoresService
{
    public async Task<IndicadoresDto> ResumenAsync(DateTime desde, DateTime hasta)
    {
        var listaOt = await ordenes.EnRangoAsync(desde, hasta);

        var preventivas = listaOt.Where(o => o.Tipo == TipoOrdenTrabajo.Preventiva
            && o.FechaProgramada.HasValue && o.Estado != EstadoOrdenTrabajo.Cancelada).ToList();
        var completadasATiempo = preventivas.Count(o =>
            o.Estado == EstadoOrdenTrabajo.Completada
            && o.CompletadaFecha.HasValue && o.CompletadaFecha.Value <= o.FechaProgramada!.Value);

        var intervenciones = listaOt
            .Where(o => o.Estado == EstadoOrdenTrabajo.Completada && o.IniciadaFecha.HasValue && o.CompletadaFecha.HasValue)
            .Select(o => (Inicio: o.IniciadaFecha!.Value, Fin: o.CompletadaFecha!.Value))
            .ToList();

        var enProceso = listaOt
            .Where(o => o.Estado == EstadoOrdenTrabajo.EnProceso && o.IniciadaFecha.HasValue)
            .Select(o => (Inicio: o.IniciadaFecha!.Value, Fin: (DateTime?)null))
            .ToList();

        return new IndicadoresDto(
            OrdenesProgramadas: preventivas.Count,
            OrdenesCompletadasATiempo: completadasATiempo,
            CumplimientoPlan: IndicadoresCalculadora.CumplimientoPlan(preventivas.Count, completadasATiempo),
            MttrHoras: IndicadoresCalculadora.Mttr(intervenciones),
            DisponibilidadPromedio: IndicadoresCalculadora.Disponibilidad(enProceso, desde, hasta),
            OrdenesAbiertas: listaOt.Count(o => o.Estado is EstadoOrdenTrabajo.Abierta or EstadoOrdenTrabajo.EnProceso),
            OrdenesVencidas: preventivas.Count(o =>
                o.Estado is EstadoOrdenTrabajo.Abierta or EstadoOrdenTrabajo.EnProceso
                && o.FechaProgramada.HasValue && o.FechaProgramada.Value < DateTime.Today));
    }

    public async Task<IReadOnlyList<CostoActivoDto>> CostosPorActivoAsync(DateTime desde, DateTime hasta)
    {
        var listaOt = await ordenes.EnRangoAsync(desde, hasta);
        return listaOt
            .Where(o => o.Estado == EstadoOrdenTrabajo.Completada)
            .ToList()
            .GroupBy(o => o.Activo)
            .Select(g => new CostoActivoDto(
                g.Key.Id, g.Key.Codigo, g.Key.Nombre,
                Math.Round(g.Sum(o => o.CostoRepuestos), 2),
                Math.Round(g.Sum(o => o.CostoExterno), 2),
                Math.Round(g.Sum(o => o.CostoRepuestos + o.CostoExterno), 2),
                g.Count(),
                Math.Round(g.Sum(o => o.HorasTrabajo), 1)))
            .OrderByDescending(c => c.CostoTotal)
            .ToList();
    }
}
