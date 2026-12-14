namespace RomaPro.Application.Modules.Notificaciones.Dtos;

public record NotificacionDto(Guid Id, string Tipo, string Titulo, string? Mensaje, string? Url,
    bool Leida, DateTime? LeidaFecha, DateTime FechaCreacion);

public record NotificacionFiltro(string? Texto, string? Tipo, bool? Leida);

/// <summary>Contadores para la campana del shell (no-leídas de la bandeja personal).</summary>
public record ContadorNotificacionesDto(int NoLeidas, int Total);

/// <summary>Alerta operativa consolidada (panel de vencimientos/stock).</summary>
public record AlertaOperativaDto(string Categoria, string Titulo, string Detalle,
    DateTime? FechaReferencia, int DiasRestantes, bool Vencido, string? Url);

public record EnvioEmailDto(Guid Id, string DestinatarioEmail, string? DestinatarioNombre,
    string Asunto, string Estado, int Intentos, DateTime? EnviadoFecha, string? UltimoError,
    DateTime ProximoIntento, DateTime FechaCreacion, Guid? NotificacionId);

public record EnvioEmailFiltro(string? Texto, string? Estado);

public record ResumenEnviosDto(int EnColados, int Enviados, int Fallidos, int Abandonados, bool SmtpConfigurado);
