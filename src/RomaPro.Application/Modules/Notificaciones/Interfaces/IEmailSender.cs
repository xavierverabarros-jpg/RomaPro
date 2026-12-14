namespace RomaPro.Application.Modules.Notificaciones.Interfaces;

/// <summary>
/// Puerto de envío SMTP. La implementación (Infrastructure) lee la configuración;
/// si no hay SMTP configurado, opera en modo "log" (no falla, registra).
/// </summary>
public interface IEmailSender
{
    /// <summary>¿Hay SMTP configurado? (modo log si es false).</summary>
    bool Configurado { get; }

    /// <summary>Envía el email y lanza excepción si el SMTP falla (el caller gestiona reintentos).</summary>
    Task EnviarAsync(string destinatarioEmail, string destinatarioNombre, string asunto, string cuerpoHtml, CancellationToken ct = default);
}

/// <summary>Opciones de configuración SMTP (section "Smtp" del appsettings/user-secrets).</summary>
public class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;
    public bool Ssl { get; set; } = true;
    public string Usuario { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string RemitenteEmail { get; set; } = string.Empty;
    public string RemitenteNombre { get; set; } = "RomaPro";
    /// <summary>URL pública de la plataforma (para los enlaces de los emails); sin / final.</summary>
    public string UrlBase { get; set; } = string.Empty;
    /// <summary>Ciclo del worker despachador en segundos.</summary>
    public int CicloSegundos { get; set; } = 60;
}
