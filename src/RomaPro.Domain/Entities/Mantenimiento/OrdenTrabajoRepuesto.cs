using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Domain.Entities.Mantenimiento;

/// <summary>Línea de repuesto de una OT. Al Completar genera egreso a Inventarios (CPP).</summary>
public class OrdenTrabajoRepuesto : EntityBase
{
    public Guid OrdenTrabajoId { get; set; }
    public OrdenDeTrabajo OrdenTrabajo { get; set; } = null!;
    public Guid ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public Guid BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;
    public decimal Cantidad { get; set; }
}
