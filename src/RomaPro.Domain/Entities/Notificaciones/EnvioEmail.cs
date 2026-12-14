using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Notificaciones;

public enum EstadoEnvioEmail { EnColado = 0, Enviado = 1, Fallido = 2, Abandonado = 3 }

/// <summary>
/// Bitácora de envíos de email (outbox pattern). El dispatcher de notificaciones
/// encola aquí en la MISMA transacción que la notificación; un worker en background
/// envía con reintentos exponenciales y abandona tras el tope. Nunca borra filas:
/// es la trazabilidad de "enviado/entregado/fallido" que pide la propuesta.
/// </summary>
public class EnvioEmail : EntityBase
{
    public string DestinatarioEmail { get; set; } = string.Empty;
    public string? DestinatarioNombre { get; set; }
    public string Asunto { get; set; } = string.Empty;
    public string Cuerpo { get; set; } = string.Empty;              // HTML simple
    /// <summary>Notificación de bandeja que originó el envío (trazabilidad cruzada).</summary>
    public Guid? NotificacionId { get; set; }
    public EstadoEnvioEmail Estado { get; set; } = EstadoEnvioEmail.EnColado;
    public int Intentos { get; set; }
    public DateTime? EnviadoFecha { get; set; }
    public string? UltimoError { get; set; }
    /// <summary>El worker no reintenta antes de esta fecha (backoff exponencial).</summary>
    public DateTime ProximoIntento { get; set; }

    public const int MaxIntentos = 5;

    /// <summary>Backoff exponencial: 1, 2, 4, 8, 16 minutos. Abandona tras MaxIntentos.</summary>
    public void RegistrarFallo(string error, DateTime cuando)
    {
        Intentos++;
        UltimoError = error.Trim()[..Math.Min(error.Trim().Length, 1000)];
        if (Intentos >= MaxIntentos)
        {
            Estado = EstadoEnvioEmail.Abandonado;
            return;
        }
        ProximoIntento = cuando.AddMinutes(Math.Pow(2, Intentos - 1));
    }

    public void RegistrarEnvio(DateTime cuando)
    {
        Estado = EstadoEnvioEmail.Enviado;
        EnviadoFecha = cuando;
        UltimoError = null;
    }

    /// <summary>Pura y testeable: ¿toca reintentar ahora?</summary>
    public bool DebeIntentar(DateTime ahora) =>
        Estado == EstadoEnvioEmail.EnColado && ahora >= ProximoIntento;
}
