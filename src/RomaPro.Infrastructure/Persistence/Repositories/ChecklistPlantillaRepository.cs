using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class ChecklistPlantillaRepository(AppDbContext db) : IChecklistPlantillaRepository
{
    public async Task<(ChecklistPlantilla? Plantilla, int TotalItems)> ObtenerPrimeraActivaAsync()
    {
        var plantilla = await db.ChecklistPlantillas
            .Include(c => c.Items)
            .FirstOrDefaultAsync(p => !p.Anulado);
        var total = plantilla?.Items.Count(i => !i.Anulado) ?? 0;
        return (plantilla, total);
    }
}
