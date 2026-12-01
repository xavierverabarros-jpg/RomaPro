using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Services;

/// <summary>
/// Orquesta el flujo Potencial → EnHomologación → Activo con checklist documental.
/// La aprobación exige TODOS los ítems obligatorios cumplidos (regla de negocio core).
/// </summary>
public class HomologacionService(
    IHomologacionRepository homologaciones,
    IRepository<Homologacion> repoHomologaciones,
    IRepository<Asociado> asociados,
    IChecklistPlantillaRepository plantillas,
    IUnitOfWork uow,
    TimeProvider time) : IHomologacionService
{
    public async Task<Result<HomologacionDto>> IniciarAsync(Guid asociadoId)
    {
        var asociado = await asociados.ObtenerPorIdAsync(asociadoId);
        if (asociado is null) return Result<HomologacionDto>.Fallar("Asociado no encontrado.");
        if (asociado.Estado != EstadoAsociado.Potencial)
            return Result<HomologacionDto>.Fallar("Solo los asociados en estado Potencial pueden entrar en homologación.");

        var yaActiva = await homologaciones.ObtenerActivaAsync(asociadoId);
        if (yaActiva is not null) return Result<HomologacionDto>.Fallar("El asociado ya tiene una homologación en proceso.");

        // Plantilla según el primer tipo que exija homologación (o la primera disponible)
        var (plantilla, totalItems) = await plantillas.ObtenerPrimeraActivaAsync();
        if (plantilla is null || totalItems == 0) return Result<HomologacionDto>.Fallar("No hay checklist de homologación configurado.");
        if (plantilla is null) return Result<HomologacionDto>.Fallar("No hay checklist de homologación configurado.");

        var homologacion = new Homologacion
        {
            AsociadoId = asociadoId,
            ChecklistPlantillaId = plantilla.Id,
            Estado = EstadoHomologacion.EnProceso,
            FechaInicio = time.GetUtcNow().UtcDateTime
        };
        foreach (var item in plantilla.Items.Where(i => !i.Anulado).OrderBy(i => i.Orden))
            homologacion.Items.Add(new HomologacionItem { PlantillaItemId = item.Id });

        asociado.CambiarEstado(EstadoAsociado.EnHomologacion);

        await repoHomologaciones.AgregarAsync(homologacion);
        await uow.GuardarCambiosAsync();
        return Result<HomologacionDto>.Ok(Mapear(homologacion));
    }

    public async Task<HomologacionDto?> ObtenerAsync(Guid homologacionId)
    {
        var h = await homologaciones.ObtenerConItemsAsync(homologacionId);
        return h is null ? null : Mapear(h);
    }

    public async Task<Result> MarcarItemAsync(Guid homologacionId, Guid itemId, bool cumplido, Guid? documentoAsociadoId, string? observaciones)
    {
        var h = await homologaciones.ObtenerConItemsAsync(homologacionId);
        if (h is null) return Result.Fallar("Homologación no encontrada.");
        if (h.Estado != EstadoHomologacion.EnProceso) return Result.Fallar("La homologación ya está cerrada.");

        var item = h.Items.FirstOrDefault(i => i.Id == itemId);
        if (item is null) return Result.Fallar("Ítem no encontrado.");

        item.Cumplido = cumplido;
        item.DocumentoAsociadoId = documentoAsociadoId;
        item.Observaciones = observaciones?.Length > 500 ? observaciones[..500] : observaciones;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AprobarAsync(Guid homologacionId)
    {
        var h = await homologaciones.ObtenerConItemsAsync(homologacionId);
        if (h is null) return Result.Fallar("Homologación no encontrada.");
        if (h.Estado != EstadoHomologacion.EnProceso) return Result.Fallar("La homologación ya está cerrada.");

        var obligatoriosPendientes = h.Items
            .Where(i => i.PlantillaItem.Obligatorio && !i.PlantillaItem.Anulado && !i.Cumplido)
            .Select(i => i.PlantillaItem.Descripcion)
            .ToList();
        if (obligatoriosPendientes.Count > 0)
            return Result.Fallar("No se puede aprobar: faltan ítems obligatorios: " + string.Join(", ", obligatoriosPendientes));

        var asociado = await asociados.ObtenerPorIdAsync(h.AsociadoId);
        if (asociado is null) return Result.Fallar("Asociado no encontrado.");

        h.Estado = EstadoHomologacion.Aprobada;
        h.FechaCierre = time.GetUtcNow().UtcDateTime;
        asociado.CambiarEstado(EstadoAsociado.Activo); // regla: homologación aprobada → activo

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> RechazarAsync(Guid homologacionId, string? observaciones)
    {
        var h = await homologaciones.ObtenerConItemsAsync(homologacionId);
        if (h is null) return Result.Fallar("Homologación no encontrada.");
        if (h.Estado != EstadoHomologacion.EnProceso) return Result.Fallar("La homologación ya está cerrada.");

        h.Estado = EstadoHomologacion.Rechazada;
        h.FechaCierre = time.GetUtcNow().UtcDateTime;
        h.Observaciones = observaciones?.Length > 1000 ? observaciones[..1000] : observaciones;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> DesecharAsync(Guid homologacionId)
    {
        var h = await homologaciones.ObtenerConItemsAsync(homologacionId);
        if (h is null) return Result.Fallar("Homologación no encontrada.");
        if (h.Estado != EstadoHomologacion.EnProceso) return Result.Fallar("La homologación ya está cerrada.");

        var asociado = await asociados.ObtenerPorIdAsync(h.AsociadoId);
        h.Estado = EstadoHomologacion.Desechada;
        h.FechaCierre = time.GetUtcNow().UtcDateTime;
        asociado?.CambiarEstado(EstadoAsociado.Potencial); // vuelve a Potencial
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public static HomologacionDto Mapear(Homologacion h) => new(
        h.Id, h.ChecklistPlantilla.Nombre, h.Estado.ToString(), h.FechaInicio, h.FechaCierre,
        h.ResueltaPor, h.Observaciones,
        h.Items.Where(i => !i.Anulado).Select(i => new HomologacionItemDto(
            i.Id, i.PlantillaItem.Descripcion, i.PlantillaItem.Obligatorio, i.Cumplido,
            i.DocumentoAsociadoId, i.Observaciones)).ToList());
}
