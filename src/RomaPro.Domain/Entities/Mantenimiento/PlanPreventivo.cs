using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Mantenimiento;

/// <summary>
/// Plan de mantenimiento preventivo por calendario. Genera OTs preventivas
/// cuando ProximaGeneracion llega a hoy (bucle con tope anti run-away).
/// </summary>
public class PlanPreventivo : EntityBase
{
    public string Nombre { get; set; } = string.Empty;
    public Guid ActivoId { get; set; }
    public Activo Activo { get; set; } = null!;
    public FrecuenciaPlan FrecuenciaTipo { get; set; }
    public int FrecuenciaValor { get; set; }
    public string TituloPlantilla { get; set; } = string.Empty;
    public string? DescripcionTrabajo { get; set; }
    public PrioridadOrden PrioridadDefault { get; set; } = PrioridadOrden.Media;
    public DateTime ProximaGeneracion { get; set; }
    /// <summary>Pausa del plan sin anularlo.</summary>
    public bool Vigente { get; set; } = true;
    public DateTime? UltimaGeneracion { get; set; }

    /// <summary>Pura y testeable: próxima fecha = base + frecuencia.</summary>
    public DateTime CalcularProxima(DateTime baseFecha) => FrecuenciaTipo switch
    {
        FrecuenciaPlan.Dias => baseFecha.AddDays(FrecuenciaValor),
        FrecuenciaPlan.Semanas => baseFecha.AddDays(7 * FrecuenciaValor),
        FrecuenciaPlan.Meses => baseFecha.AddMonths(FrecuenciaValor),
        _ => throw new InvalidOperationException("Frecuencia no soportada.")
    };

    public void Activar(bool vigente) => Vigente = vigente;
}
