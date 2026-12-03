using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Mantenimiento;

public enum CriticidadActivo { Baja = 0, Media = 1, Alta = 2, Critica = 3 }

public enum EstadoActivo { Operativo = 0, EnMantenimiento = 1, FueraDeServicio = 2, Baja = 3 }

public enum TipoOrdenTrabajo { Correctiva = 0, Preventiva = 1 }

public enum PrioridadOrden { Baja = 0, Media = 1, Alta = 2, Urgente = 3 }

public enum EstadoOrdenTrabajo { Abierta = 0, EnProceso = 1, Completada = 2, Cancelada = 3 }

public enum FrecuenciaPlan { Dias = 0, Semanas = 1, Meses = 2 }

/// <summary>Catálogo de categorías de activo (Bomba, Vehículo, Compresor…).</summary>
public class CategoriaActivo : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
}
