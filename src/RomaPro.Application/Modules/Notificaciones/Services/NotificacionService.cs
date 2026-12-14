using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Dtos;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Domain.Entities.Notificaciones;

namespace RomaPro.Application.Modules.Notificaciones.Services;

/// <summary>
/// Bandeja personal de notificaciones. IDOR server-side: todas las operaciones
/// validan que la notificación pertenezca al usuario autenticado.
/// </summary>
public class NotificacionService(
    IRepository<Notificacion> repo,
    IUnitOfWork uow,
    TimeProvider time) : INotificacionService
{
    public async Task<PagedResult<NotificacionDto>> MiBandejaAsync(string usuarioId, NotificacionFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await repo.ListarPagedAsync(pagina, tamanoPagina,
            filtro: n => n.UsuarioDestinoId == usuarioId
                && (string.IsNullOrWhiteSpace(filtro.Texto)
                    || (n.Titulo != null && n.Titulo.Contains(filtro.Texto))
                    || (n.Mensaje != null && n.Mensaje.Contains(filtro.Texto)))
                && (!filtro.Leida.HasValue || n.Leida == filtro.Leida.Value)
                && (string.IsNullOrEmpty(filtro.Tipo) || n.Tipo.ToString() == filtro.Tipo),
            includes: null,
            ordenPor: n => n.FechaCreacion, descendente: true);

        return new PagedResult<NotificacionDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<ContadorNotificacionesDto> ContadorAsync(string usuarioId)
    {
        var todas = await repo.ListarAsync(n => n.UsuarioDestinoId == usuarioId);
        var noLeidas = todas.Count(n => !n.Leida);
        return new ContadorNotificacionesDto(noLeidas, todas.Count);
    }

    public async Task<Result> MarcarLeidaAsync(Guid id, string usuarioId)
    {
        var n = await repo.ObtenerPorIdAsync(id);
        if (n is null) return Result.Fallar("Notificación no encontrada.");
        if (n.UsuarioDestinoId != usuarioId) return Result.Fallar("Solo el destinatario puede marcar su notificación.");
        n.MarcarLeida(time.GetUtcNow().UtcDateTime);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> MarcarTodasLeidasAsync(string usuarioId)
    {
        var pendientes = await repo.ListarAsync(n => n.UsuarioDestinoId == usuarioId && !n.Leida);
        var ahora = time.GetUtcNow().UtcDateTime;
        foreach (var n in pendientes) n.MarcarLeida(ahora);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> EliminarAsync(Guid id, string usuarioId)
    {
        var n = await repo.ObtenerPorIdAsync(id);
        if (n is null) return Result.Fallar("Notificación no encontrada.");
        if (n.UsuarioDestinoId != usuarioId) return Result.Fallar("Solo el destinatario puede eliminar su notificación.");
        repo.Anular(n);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public static NotificacionDto Mapear(Notificacion n) => new(
        n.Id, n.Tipo.ToString(), n.Titulo, n.Mensaje, n.Url, n.Leida, n.LeidaFecha, n.FechaCreacion);
}
