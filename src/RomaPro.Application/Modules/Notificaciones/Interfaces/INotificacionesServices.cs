using RomaPro.Application.Common;
using RomaPro.Application.Modules.Notificaciones.Dtos;

namespace RomaPro.Application.Modules.Notificaciones.Interfaces;

public interface INotificacionService
{
    /// <summary>Bandeja del usuario autenticado (IDOR: resuelta desde el usuario, nunca de input).</summary>
    Task<PagedResult<NotificacionDto>> MiBandejaAsync(string usuarioId, NotificacionFiltro filtro, int pagina, int tamanoPagina);
    Task<ContadorNotificacionesDto> ContadorAsync(string usuarioId);
    Task<Result> MarcarLeidaAsync(Guid id, string usuarioId);
    Task<Result> MarcarTodasLeidasAsync(string usuarioId);
    Task<Result> EliminarAsync(Guid id, string usuarioId);
}

/// <summary>Bitácora de envíos de email para la pantalla de administración.</summary>
public interface IEnvioEmailService
{
    Task<PagedResult<EnvioEmailDto>> BuscarAsync(EnvioEmailFiltro filtro, int pagina, int tamanoPagina);
    /// <summary>Reencola un envío Fallido/Abandonado (reinicio de intentos).</summary>
    Task<Result> ReencolarAsync(Guid id);
    /// <summary>Reencola TODOS los Fallido/Abandonado (botón de rescate masivo).</summary>
    Task<Result<int>> ReencolarTodosAsync();
    Task<ResumenEnviosDto> ResumenAsync();
}

/// <summary>
/// Puerto anti-ciclo: definido en Application, implementado en Infrastructure.
/// Crea notificaciones personales desde los servicios de otros módulos.
/// Los envíos fallan suave (log) para NO romper el flujo de negocio del caller.
/// </summary>
public interface INotificacionDispatcher
{
    Task NotificarAsync(string usuarioDestinoId, TipoDto tipo, string titulo, string? mensaje = null, string? url = null);

    /// <summary>Notifica a todos los usuarios con el permiso indicado (para aprobadores).</summary>
    Task NotificarConPermisoAsync(string codigoPermiso, TipoDto tipo, string titulo, string? mensaje = null, string? url = null);
}

/// <summary>Tipos serializables del dispatcher (evita exponer el enum de Domain a módulos que no lo referencian).</summary>
public enum TipoDto { Informativa, Aprobacion, Rechazo, Alerta }

/// <summary>
/// Panel de alertas operativas consolidado: documentos de asociados, contratos y
/// documentos de empleados, stock bajo mínimo, planes preventivos a generar y OTs vencidas.
/// Cada categoría solo se incluye si el usuario tiene el permiso de su módulo origen.
/// </summary>
public interface IAlertasService
{
    Task<IReadOnlyList<AlertaOperativaDto>> ObtenerAlertasAsync(string usuarioId, int dias);
}
