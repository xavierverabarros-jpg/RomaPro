using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Domain.Entities.Notificaciones;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Notificaciones;

/// <summary>
/// Worker outbox: envía los EnvioEmail EnColados cuyo ProximoIntento llegó, con
/// backoff exponencial gestionado por la propia entidad. Un contexto EF propio por
/// ciclo (servicio scoped) para no pisar el request-pipeline. Los fallos de un email
/// NO detienen el ciclo (se procesan los demás).
/// </summary>
public class EnvioEmailWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<SmtpOptions> options,
    ILogger<EnvioEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("EnvioEmailWorker iniciado (ciclo {Segundos}s, SMTP: {Host})",
            options.Value.CicloSegundos,
            string.IsNullOrWhiteSpace(options.Value.Host) ? "NO configurado (modo bandeja interna)" : options.Value.Host);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcesarColaAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error en ciclo del EnvioEmailWorker");
            }
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(10, options.Value.CicloSegundos)), stoppingToken);
        }
    }

    private async Task ProcesarColaAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var ahora = DateTime.UtcNow;

        if (!sender.Configurado)
        {
            // Modo log: sin SMTP los encolados permanecen EnColado sin consumir intentos
            return;
        }

        var pendientes = await db.EnviosEmail
            .Where(e => e.Estado == EstadoEnvioEmail.EnColado && e.ProximoIntento <= ahora)
            .OrderBy(e => e.FechaCreacion)
            .Take(50)
            .ToListAsync(ct);

        foreach (var envio in pendientes)
        {
            if (ct.IsCancellationRequested) return;
            try
            {
                var cuerpo = envio.Cuerpo.Replace("%URL_BASE%", options.Value.UrlBase?.TrimEnd('/') ?? "");
                await sender.EnviarAsync(envio.DestinatarioEmail, envio.DestinatarioNombre ?? "", envio.Asunto, cuerpo, ct);
                envio.RegistrarEnvio(DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                envio.RegistrarFallo(ex.Message, DateTime.UtcNow);
                logger.LogWarning("Envío a {Email} falló (intento {Intentos}): {Error}",
                    envio.DestinatarioEmail, envio.Intentos, ex.Message);
            }
            await db.SaveChangesAsync(ct);
        }
    }
}
