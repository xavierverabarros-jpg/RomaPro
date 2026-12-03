using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Domain.Entities.Mantenimiento;

/// <summary>
/// Orden de trabajo correctiva o preventiva. El costo de repuestos lo fija la
/// integración con Inventarios al completar (ConsumoRegistrado marca la idempotencia).
/// </summary>
public class OrdenDeTrabajo : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "OT-0001", único absoluto
    public Guid ActivoId { get; set; }
    public Activo Activo { get; set; } = null!;
    public TipoOrdenTrabajo Tipo { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public PrioridadOrden Prioridad { get; set; } = PrioridadOrden.Media;
    public EstadoOrdenTrabajo Estado { get; set; } = EstadoOrdenTrabajo.Abierta;
    public Guid? TecnicoAsignadoId { get; set; }
    public Empleado? TecnicoAsignado { get; set; }
    public Guid? PlanPreventivoId { get; set; }                      // null = correctiva manual
    public PlanPreventivo? PlanPreventivo { get; set; }
    public DateTime? FechaProgramada { get; set; }                   // preventivas
    public DateTime? IniciadaFecha { get; set; }
    public DateTime? CompletadaFecha { get; set; }
    public decimal HorasTrabajo { get; set; }
    public decimal CostoExterno { get; set; }
    public decimal CostoRepuestos { get; set; }

    public string? IniciadaPor { get; set; }
    public string? CompletadaPor { get; set; }
    public string? CanceladaPor { get; set; }
    public DateTime? CanceladaFecha { get; set; }
    public string? MotivoCancelacion { get; set; }
    /// <summary>Idempotencia visible del egreso a inventario.</summary>
    public bool ConsumoRegistrado { get; set; }

    public ICollection<OrdenTrabajoRepuesto> Repuestos { get; set; } = new List<OrdenTrabajoRepuesto>();

    public void Iniciar(string usuario, DateTime cuando)
    {
        if (Estado != EstadoOrdenTrabajo.Abierta)
            throw new InvalidOperationException($"Solo una OT Abierta puede iniciarse (actual: {Estado}).");
        Estado = EstadoOrdenTrabajo.EnProceso;
        IniciadaPor = usuario;
        IniciadaFecha = cuando;
    }

    /// <summary>EnProceso → Completada. El costo de repuestos lo fija la integración con Inventarios.</summary>
    public void Completar(decimal horasTrabajo, decimal costoExterno, decimal costoRepuestos,
        string usuario, DateTime cuando)
    {
        if (Estado != EstadoOrdenTrabajo.EnProceso)
            throw new InvalidOperationException($"Solo una OT EnProceso puede completarse (actual: {Estado}).");
        if (horasTrabajo <= 0)
            throw new InvalidOperationException("Las horas de trabajo deben ser mayores que cero.");
        if (costoExterno < 0 || costoRepuestos < 0)
            throw new InvalidOperationException("Los costos no pueden ser negativos.");
        Estado = EstadoOrdenTrabajo.Completada;
        HorasTrabajo = horasTrabajo;
        CostoExterno = costoExterno;
        CostoRepuestos = costoRepuestos;
        CompletadaPor = usuario;
        CompletadaFecha = cuando;
    }

    public void Cancelar(string motivo, string usuario, DateTime cuando)
    {
        if (Estado is EstadoOrdenTrabajo.Completada or EstadoOrdenTrabajo.Cancelada)
            throw new InvalidOperationException($"No se puede cancelar una OT en estado {Estado}.");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo de cancelación es obligatorio.");
        Estado = EstadoOrdenTrabajo.Cancelada;
        CanceladaPor = usuario;
        CanceladaFecha = cuando;
        MotivoCancelacion = motivo.Trim();
    }

    /// <summary>Solo OT vivas (Abierta/EnProceso) aceptan líneas de repuestos.</summary>
    public bool AceptaRepuestos() => Estado is EstadoOrdenTrabajo.Abierta or EstadoOrdenTrabajo.EnProceso;
}
