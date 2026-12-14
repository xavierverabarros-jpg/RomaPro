using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.Mantenimiento.Services;

public class OrdenTrabajoService(
    IOrdenTrabajoRepository ordenes,
    IActivoRepository activos,
    IPlanPreventivoRepository planes,
    IEmpleadoRepository empleados,
    IInventarioIntegracionService inventario,
    INotificacionDispatcher notificaciones,
    IRepository<OrdenDeTrabajo> repoBase,
    IRepository<OrdenTrabajoRepuesto> repoRepuestos,
    IUnitOfWork uow,
    TimeProvider time) : IOrdenTrabajoService
{
    public async Task<PagedResult<OrdenTrabajoDto>> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await ordenes.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<OrdenTrabajoDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<OrdenTrabajoDto?> ObtenerAsync(Guid id)
    {
        var o = await ordenes.ObtenerConDetallesAsync(id);
        return o is null ? null : Mapear(o);
    }

    public async Task<Result<OrdenTrabajoDto>> CrearAsync(OrdenTrabajoInput input, string usuarioId)
    {
        var error = Validar(input);
        if (error != null) return Result<OrdenTrabajoDto>.Fallar(error);

        var activo = await activos.ObtenerFichaAsync(input.ActivoId);
        if (activo is null) return Result<OrdenTrabajoDto>.Fallar("Activo no encontrado.");
        if (activo.Estado == EstadoActivo.Baja || !activo.VisibleEnCatalogo)
            return Result<OrdenTrabajoDto>.Fallar("El activo está dado de baja o anulado.");

        if (input.TecnicoAsignadoId.HasValue)
        {
            var tecnico = await empleados.ObtenerFichaAsync(input.TecnicoAsignadoId.Value);
            if (tecnico is null || tecnico.Estado != EstadoEmpleado.Activo)
                return Result<OrdenTrabajoDto>.Fallar("El técnico asignado no existe o no está Activo.");
        }

        if (input.Tipo == TipoOrdenTrabajo.Preventiva && !input.FechaProgramada.HasValue)
            return Result<OrdenTrabajoDto>.Fallar("Las OTs preventivas requieren fecha programada.");
        if (input.FechaProgramada.HasValue && input.FechaProgramada.Value < DateTime.Today.AddYears(-1))
            return Result<OrdenTrabajoDto>.Fallar("La fecha programada no puede ser más de 1 año en el pasado.");

        var orden = new OrdenDeTrabajo
        {
            Codigo = await ordenes.SiguienteCodigoAsync(),
            ActivoId = input.ActivoId,
            Tipo = input.Tipo,
            Titulo = input.Titulo.Trim(),
            Descripcion = input.Descripcion?.Trim(),
            Prioridad = input.Prioridad,
            TecnicoAsignadoId = input.TecnicoAsignadoId,
            FechaProgramada = input.FechaProgramada,
            Estado = EstadoOrdenTrabajo.Abierta
        };
        await repoBase.AgregarAsync(orden);
        await uow.GuardarCambiosAsync();
        await NotificarTecnicoAsync(orden);
        var ficha = await ordenes.ObtenerConDetallesAsync(orden.Id);
        return Result<OrdenTrabajoDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> EditarAsync(Guid id, OrdenTrabajoInput input, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        if (orden.Estado != EstadoOrdenTrabajo.Abierta)
            return Result.Fallar("Solo las OTs Abiertas pueden editarse.");

        var error = Validar(input);
        if (error != null) return Result.Fallar(error);

        orden.Titulo = input.Titulo.Trim();
        orden.Descripcion = input.Descripcion?.Trim();
        orden.Prioridad = input.Prioridad;
        var tecnicoAnterior = orden.TecnicoAsignadoId;
        orden.TecnicoAsignadoId = input.TecnicoAsignadoId;
        orden.FechaProgramada = input.FechaProgramada;
        await uow.GuardarCambiosAsync();
        // Notificar solo si cambió el técnico asignado
        if (input.TecnicoAsignadoId.HasValue && input.TecnicoAsignadoId != tecnicoAnterior)
            await NotificarTecnicoAsync(orden);
        return Result.Ok();
    }

    public async Task<Result> AgregarRepuestoAsync(Guid ordenId, OrdenRepuestoInput input, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(ordenId);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        if (!orden.AceptaRepuestos())
            return Result.Fallar("Solo las OTs Abiertas o EnProceso aceptan repuestos.");
        if (input.Cantidad <= 0)
            return Result.Fallar("La cantidad debe ser mayor que cero.");

        var linea = new OrdenTrabajoRepuesto
        {
            ArticuloId = input.ArticuloId,
            BodegaId = input.BodegaId,
            Cantidad = input.Cantidad
        };
        await repoRepuestos.AgregarAsync(linea);
        orden.Repuestos.Add(linea);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> QuitarRepuestoAsync(Guid ordenId, Guid lineaId, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(ordenId);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        if (!orden.AceptaRepuestos())
            return Result.Fallar("Solo las OTs Abiertas o EnProceso permiten quitar repuestos.");

        var linea = orden.Repuestos.FirstOrDefault(r => r.Id == lineaId);
        if (linea is null) return Result.Fallar("Repuesto no encontrado en la orden.");
        repoRepuestos.EliminarFisico(linea);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> IniciarAsync(Guid id, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        try
        {
            orden.Iniciar(usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        // Auto-estado del activo: EnProceso → activo EnMantenimiento
        if (orden.Activo.Estado == EstadoActivo.Operativo)
            orden.Activo.CambiarEstado(EstadoActivo.EnMantenimiento);

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CompletarAsync(Guid id, CompletarOrdenInput input, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        if (orden.Estado != EstadoOrdenTrabajo.EnProceso)
            return Result.Fallar("Solo una OT EnProceso puede completarse.");

        try
        {
            orden.Completar(input.HorasTrabajo, input.CostoExterno, 0m, usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();

        // Egreso de repuestos a Inventarios (todo-o-nada, idempotente)
        var egreso = await inventario.RegistrarEgresosDesdeOrdenTrabajoAsync(id, usuarioId);
        if (!egreso.Exito)
            return Result.Fallar("OT completada, pero falló el descargo de repuestos a inventarios: " + egreso.Error +
                " El reintento es seguro (no duplica stock). Use 'Reintentar consumo'.");

        orden.CostoRepuestos = egreso.Valor!;
        orden.ConsumoRegistrado = true;

        // Auto-estado del activo: vuelve a Operativo si no hay otras OTs EnProceso
        if (!await ordenes.TieneEnProcesoAsync(orden.ActivoId)
            && orden.Activo.Estado == EstadoActivo.EnMantenimiento)
            orden.Activo.CambiarEstado(EstadoActivo.Operativo);

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CancelarAsync(Guid id, string motivo, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        try
        {
            orden.Cancelar(motivo, usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        // Auto-estado del activo: vuelve a Operativo si no hay otras OTs EnProceso
        if (!await ordenes.TieneEnProcesoAsync(orden.ActivoId)
            && orden.Activo.Estado == EstadoActivo.EnMantenimiento)
            orden.Activo.CambiarEstado(EstadoActivo.Operativo);

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> ReintentarConsumoAsync(Guid id, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        if (orden.Estado != EstadoOrdenTrabajo.Completada)
            return Result.Fallar("El consumo solo se reintenta en OTs Completadas.");
        if (orden.ConsumoRegistrado)
            return Result.Fallar("El consumo de repuestos ya está registrado.");

        var egreso = await inventario.RegistrarEgresosDesdeOrdenTrabajoAsync(id, usuarioId);
        if (!egreso.Exito) return Result.Fallar(egreso.Error);

        orden.CostoRepuestos = egreso.Valor!;
        orden.ConsumoRegistrado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    private static string? Validar(OrdenTrabajoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Titulo)) return "El título es obligatorio.";
        if (input.Titulo.Trim().Length > 200) return "El título no puede exceder 200 caracteres.";
        return null;
    }

    /// <summary>Notificación fail-soft al técnico asignado de la OT.</summary>
    private async Task NotificarTecnicoAsync(OrdenDeTrabajo orden)
    {
        if (!orden.TecnicoAsignadoId.HasValue) return;
        var tecnico = await empleados.ObtenerFichaAsync(orden.TecnicoAsignadoId.Value);
        if (tecnico?.UsuarioId is not { Length: > 0 } usuarioId) return;
        await notificaciones.NotificarAsync(usuarioId, TipoDto.Informativa,
            $"OT {orden.Codigo} asignada: {orden.Titulo}",
            $"{orden.Activo?.Nombre ?? orden.ActivoId.ToString()} — prioridad {orden.Prioridad}" +
            (orden.FechaProgramada.HasValue ? $" — programada {orden.FechaProgramada.Value:dd/MM/yyyy}" : ""),
            $"/Mantenimiento/OrdenesTrabajo/Ficha/{orden.Id}");
    }

    public static OrdenTrabajoDto Mapear(OrdenDeTrabajo o) => new(
        o.Id, o.Codigo, o.ActivoId, o.Activo?.Codigo ?? "", o.Activo?.Nombre ?? "",
        o.Tipo.ToString(), o.Titulo, o.Descripcion, o.Prioridad.ToString(), o.Estado.ToString(),
        o.TecnicoAsignadoId, o.TecnicoAsignado?.NombreCompleto, o.PlanPreventivoId, o.PlanPreventivo?.Nombre,
        o.FechaProgramada, o.IniciadaFecha, o.CompletadaFecha,
        o.HorasTrabajo, o.CostoExterno, o.CostoRepuestos,
        o.MotivoCancelacion, o.ConsumoRegistrado, o.AceptaRepuestos(),
        o.Repuestos.Select(r => new OrdenRepuestoDto(
            r.Id, r.ArticuloId, r.Articulo?.Nombre ?? "", r.BodegaId, r.Bodega?.Nombre ?? "",
            r.Cantidad, 0m)).ToList());
}
