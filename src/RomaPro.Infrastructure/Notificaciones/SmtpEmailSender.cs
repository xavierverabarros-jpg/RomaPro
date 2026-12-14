using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RomaPro.Application.Modules.Notificaciones.Interfaces;

namespace RomaPro.Infrastructure.Notificaciones;

/// <summary>
/// Envío SMTP real (System.Net.Mail). Si no hay Host configurado opera en modo
/// "log": Configurado=false y el worker no intenta enviar (el sistema funciona
/// solo con bandeja interna). El password NUNCA se loguea (viene de user-secrets).
/// </summary>
public class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly SmtpOptions _opt = options.Value;

    public bool Configurado => !string.IsNullOrWhiteSpace(_opt.Host);

    public async Task EnviarAsync(string destinatarioEmail, string destinatarioNombre, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        if (!Configurado)
        {
            // Modo log: sin SMTP el motor no falla, deja rastro en el log de aplicación
            logger.LogInformation("[EMAIL-LOG] A: {Email} — {Asunto}", destinatarioEmail, asunto);
            return;
        }

        using var cliente = new SmtpClient(_opt.Host, _opt.Puerto)
        {
            EnableSsl = _opt.Ssl,
            Credentials = new NetworkCredential(_opt.Usuario, _opt.Password),
            Timeout = 15000
        };
        var mensaje = new MailMessage(
            from: new MailAddress(string.IsNullOrWhiteSpace(_opt.RemitenteEmail) ? _opt.Usuario : _opt.RemitenteEmail, _opt.RemitenteNombre),
            to: new MailAddress(destinatarioEmail, destinatarioNombre))
        {
            Subject = asunto,
            Body = cuerpoHtml,
            IsBodyHtml = true,
            SubjectEncoding = System.Text.Encoding.UTF8,
            BodyEncoding = System.Text.Encoding.UTF8
        };
        await cliente.SendMailAsync(mensaje, ct);
    }
}
