using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Interfaces;

/// <summary>Plantilla de checklist con sus ítems (queries específicas del módulo).</summary>
public interface IChecklistPlantillaRepository
{
    Task<(Domain.Entities.Asociados.ChecklistPlantilla? Plantilla, int TotalItems)> ObtenerPrimeraActivaAsync();
}
