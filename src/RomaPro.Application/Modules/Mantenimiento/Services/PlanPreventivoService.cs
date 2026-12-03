using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;

namespace RomaPro.Application.Modules.Mantenimiento.Services;

public class PlanPreventivoService(
    IPlanPreventivoRepository planes,
    IActivoRepository activos,
    IOrdenTrabajoRepository ordenTrabajoRepo,
    IRepository<OrdenDeTrabajo> repoOrdenes,
    IRepository<PlanPreventivo> repoBase,
    IUnitOfWork uow,
    TimeProvider time) : IPlanPreventivoService
{
    public async Task<PagedResult<PlanDto>> BuscarAsync(int pagina, int tamanoPagina, bool? vigente = null)
    {
        var (items, total) = await planes.BuscarAsync(pagina, tamanoPagina, vigente);
        return new PagedResult<PlanDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<PlanDto?> ObtenerAsync(Guid id)
    {
        var p = await planes.ObtenerConDetallesAsync(id);
        return p is null ? null : Mapear(p);
    }

    public async Task<Result<PlanDto>> CrearAsync(PlanInput input, string usuarioId)
    {
        var error = Validar(input);
        if (error != null) return Result<PlanDto>.Fallar(error);
        if (await planes.ExisteNombreAsync(input.Nombre.Trim()))
            return Result<PlanDto>.Fallar($"Ya existe un plan con el nombre {input.Nombre.Trim()}.");
        if (await activos.ObtenerFichaAsync(input.ActivoId) is null)
            return Result<PlanDto>.Fallar("Activo no encontrado.");

        var plan = new PlanPreventivo
        {
            Nombre = input.Nombre.Trim(),
            ActivoId = input.ActivoId,
            FrecuenciaTipo = input.FrecuenciaTipo,
            FrecuenciaValor = input.FrecuenciaValor,
            TituloPlantilla = input.TituloPlantilla.Trim(),
            DescripcionTrabajo = input.DescripcionTrabajo?.Trim(),
            PrioridadDefault = input.PrioridadDefault,
            ProximaGeneracion = input.ProximaGeneracion,
            Vigente = true
        };
        await repoBase.AgregarAsync(plan);
        await uow.GuardarCambiosAsync();
        var ficha = await planes.ObtenerConDetallesAsync(plan.Id);
        return Result<PlanDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> EditarAsync(Guid id, PlanInput input, string usuarioId)
    {
        var plan = await planes.ObtenerConDetallesAsync(id);
        if (plan is null) return Result.Fallar("Plan no encontrado.");
        var error = Validar(input);
        if (error != null) return Result.Fallar(error);
        if (plan.Nombre != input.Nombre.Trim() && await planes.ExisteNombreAsync(input.Nombre.Trim(), id))
            return Result.Fallar($"Ya existe otro plan con el nombre {input.Nombre.Trim()}.");

        plan.Nombre = input.Nombre.Trim();
        plan.ActivoId = input.ActivoId;
        plan.FrecuenciaTipo = input.FrecuenciaTipo;
        plan.FrecuenciaValor = input.FrecuenciaValor;
        plan.TituloPlantilla = input.TituloPlantilla.Trim();
        plan.DescripcionTrabajo = input.DescripcionTrabajo?.Trim();
        plan.PrioridadDefault = input.PrioridadDefault;
        plan.ProximaGeneracion = input.ProximaGeneracion;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid id, string usuarioId)
    {
        var plan = await repoBase.ObtenerPorIdAsync(id);
        if (plan is null) return Result.Fallar("Plan no encontrado.");
        plan.Anulado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CambiarVigenciaAsync(Guid id, bool vigente, string usuarioId)
    {
        var plan = await repoBase.ObtenerPorIdAsync(id);
        if (plan is null) return Result.Fallar("Plan no encontrado.");
        plan.Activar(vigente);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result<int>> GenerarOrdenesVencidasAsync(string usuarioId)
    {
        var hoy = time.GetUtcNow().UtcDateTime.Date;
        var vencidos = await planes.VencidosAsync(hoy);
        var creadas = 0;

        foreach (var plan in vencidos)
        {
            var ciclos = 0;
            // Bucle con tope anti run-away por atraso prolongado
            while (plan.ProximaGeneracion <= hoy && ciclos < 12)
            {
                var orden = new OrdenDeTrabajo
                {
                    Codigo = await ordenTrabajoRepo.SiguienteCodigoAsync(),
                    ActivoId = plan.ActivoId,
                    Tipo = TipoOrdenTrabajo.Preventiva,
                    Titulo = plan.TituloPlantilla.Trim(),
                    Descripcion = plan.DescripcionTrabajo?.Trim(),
                    Prioridad = plan.PrioridadDefault,
                    PlanPreventivoId = plan.Id,
                    FechaProgramada = plan.ProximaGeneracion,
                    Estado = EstadoOrdenTrabajo.Abierta
                };
                await repoOrdenes.AgregarAsync(orden);
                plan.ProximaGeneracion = plan.CalcularProxima(plan.ProximaGeneracion);
                ciclos++;
                creadas++;
            }
            plan.UltimaGeneracion = time.GetUtcNow().UtcDateTime;
        }

        await uow.GuardarCambiosAsync();
        return Result<int>.Ok(creadas);
    }

    public static PlanDto Mapear(PlanPreventivo p) => new(
        p.Id, p.Nombre, p.ActivoId, p.Activo?.Codigo ?? "", p.Activo?.Nombre ?? "",
        p.FrecuenciaTipo.ToString(), p.FrecuenciaValor, p.TituloPlantilla, p.DescripcionTrabajo,
        p.PrioridadDefault.ToString(), p.ProximaGeneracion, p.Vigente, p.UltimaGeneracion);
    private static string? Validar(PlanInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre)) return "El nombre del plan es obligatorio.";
        if (input.FrecuenciaValor <= 0) return "La frecuencia debe ser mayor que cero.";
        if (string.IsNullOrWhiteSpace(input.TituloPlantilla)) return "El título de la plantilla es obligatorio.";
        return null;
    }
}
