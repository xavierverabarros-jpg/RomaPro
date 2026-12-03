using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Domain.Entities.Mantenimiento;

/// <summary>
/// Activo del inventario técnico. Responsable opcional vinculado a un Empleado de TH.
/// Máquina de estado: Operativo↔EnMantenimiento; →FueraDeServicio; FueraDeServicio→Operativo;
/// →Baja terminal.
/// </summary>
public class Activo : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "ACT-0001", único absoluto
    public string Nombre { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public CategoriaActivo Categoria { get; set; } = null!;
    public string UbicacionFisica { get; set; } = string.Empty;
    public CriticidadActivo Criticidad { get; set; } = CriticidadActivo.Media;
    public EstadoActivo Estado { get; set; } = EstadoActivo.Operativo;
    public DateTime? FechaCompra { get; set; }
    public decimal? CostoCompra { get; set; }
    public string? Fabricante { get; set; }
    public string? Modelo { get; set; }
    public string? NumeroSerie { get; set; }
    public Guid? ResponsableEmpleadoId { get; set; }
    public Empleado? Responsable { get; set; }
    public string? Notas { get; set; }
    /// <summary>Visible en selectores (distinto del soft-delete Anulado).</summary>
    public bool VisibleEnCatalogo { get; set; } = true;

    public ICollection<OrdenDeTrabajo> OrdenesTrabajo { get; set; } = new List<OrdenDeTrabajo>();
    public ICollection<PlanPreventivo> Planes { get; set; } = new List<PlanPreventivo>();

    public void CambiarEstado(EstadoActivo nuevo)
    {
        if (Estado == EstadoActivo.Baja)
            throw new InvalidOperationException("Un activo dado de Baja no cambia de estado.");
        var valida = nuevo switch
        {
            EstadoActivo.EnMantenimiento => Estado == EstadoActivo.Operativo,
            EstadoActivo.Operativo => Estado is EstadoActivo.EnMantenimiento or EstadoActivo.FueraDeServicio,
            EstadoActivo.FueraDeServicio => Estado is EstadoActivo.Operativo or EstadoActivo.EnMantenimiento,
            EstadoActivo.Baja => Estado is EstadoActivo.Operativo or EstadoActivo.EnMantenimiento or EstadoActivo.FueraDeServicio,
            _ => false
        };
        if (!valida)
            throw new InvalidOperationException($"Transición de {Estado} a {nuevo} no permitida.");
        Estado = nuevo;
    }
}
