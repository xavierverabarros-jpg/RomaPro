using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Asociados;

public class EvaluacionProveedor : EntityBase
{
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;

    public int Anio { get; set; }
    public int Mes { get; set; }

    public int Cumplimiento { get; set; }   // 0–100
    public int Calidad { get; set; }        // 0–100
    public int Plazos { get; set; }         // 0–100

    public string? Comentarios { get; set; }
    public string EvaluadoPor { get; set; } = string.Empty;

    public decimal Promedio => Math.Round((Cumplimiento + Calidad + Plazos) / 3m, 1);

    public void Validar()
    {
        if (Anio is < 2000 or > 2100) throw new InvalidOperationException("Año de evaluación inválido.");
        if (Mes is < 1 or > 12) throw new InvalidOperationException("Mes de evaluación inválido.");
        if (Cumplimiento is < 0 or > 100) throw new InvalidOperationException("Cumplimiento debe estar entre 0 y 100.");
        if (Calidad is < 0 or > 100) throw new InvalidOperationException("Calidad debe estar entre 0 y 100.");
        if (Plazos is < 0 or > 100) throw new InvalidOperationException("Plazos debe estar entre 0 y 100.");
    }
}
