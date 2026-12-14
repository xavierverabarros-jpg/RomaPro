using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Dtos;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Domain.Entities.Notificaciones;

namespace RomaPro.Application.Modules.Notificaciones.Services;

/// <summary>Bitácora de envíos: consulta, reencolado individual y masivo.</summary>
public class EnvioEmailService(
    IRepository<EnvioEmail> repo,
    IEmailSender emailSender,
    IUnitOfWork uow,
    TimeProvider time) : IEnvioEmailService
{
    public async Task<PagedResult<EnvioEmailDto>> BuscarAsync(EnvioEmailFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await repo.ListarPagedAsync(pagina, tamanoPagina,
            filtro: e => (string.IsNullOrWhiteSpace(filtro.Texto)
                    || (e.DestinatarioEmail.Contains(filtro.Texto))
                    || (e.Asunto.Contains(filtro.Texto)))
                && (string.IsNullOrEmpty(filtro.Estado) || e.Estado.ToString() == filtro.Estado),
            ordenPor: e => e.FechaCreacion, descendente: true);

        return new PagedResult<EnvioEmailDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<Result> ReencolarAsync(Guid id)
    {
        var envio = await repo.ObtenerPorIdAsync(id);
        if (envio is null) return Result.Fallar("Envío no encontrado.");
        if (envio.Estado == EstadoEnvioEmail.EnColado)
            return Result.Fallar("El envío ya está en cola.");
        envio.Estado = EstadoEnvioEmail.EnColado;
        envio.Intentos = 0;
        envio.ProximoIntento = time.GetUtcNow().UtcDateTime;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result<int>> ReencolarTodosAsync()
    {
        var fallidos = await repo.ListarAsync(e =>
            e.Estado == EstadoEnvioEmail.Fallido || e.Estado == EstadoEnvioEmail.Abandonado);
        var ahora = time.GetUtcNow().UtcDateTime;
        foreach (var e in fallidos)
        {
            e.Estado = EstadoEnvioEmail.EnColado;
            e.Intentos = 0;
            e.ProximoIntento = ahora;
        }
        await uow.GuardarCambiosAsync();
        return Result<int>.Ok(fallidos.Count);
    }

    public async Task<ResumenEnviosDto> ResumenAsync()
    {
        var todos = await repo.ListarAsync();
        return new ResumenEnviosDto(
            todos.Count(e => e.Estado == EstadoEnvioEmail.EnColado),
            todos.Count(e => e.Estado == EstadoEnvioEmail.Enviado),
            todos.Count(e => e.Estado == EstadoEnvioEmail.Fallido),
            todos.Count(e => e.Estado == EstadoEnvioEmail.Abandonado),
            emailSender.Configurado);
    }

    public static EnvioEmailDto Mapear(EnvioEmail e) => new(
        e.Id, e.DestinatarioEmail, e.DestinatarioNombre, e.Asunto, e.Estado.ToString(),
        e.Intentos, e.EnviadoFecha, e.UltimoError, e.ProximoIntento, e.FechaCreacion, e.NotificacionId);
}
