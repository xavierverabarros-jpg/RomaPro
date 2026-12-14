using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Notificaciones;

public enum TipoNotificacion
{
    Informativa = 0,
    Aprobacion = 1,
    Rechazo = 2,
    Alerta = 3
}

/// <summary>
/// Notificación personal de un usuario de la plataforma (bandeja 1:1).
/// IDOR por construcción: UsuarioDestinoId se fija server-side desde el evento;
/// el destinatario nunca llega por input del cliente.
/// </summary>
public class Notificacion : EntityBase
{
    public string UsuarioDestinoId { get; set; } = string.Empty;     // FK Identity (string)
    public TipoNotificacion Tipo { get; set; } = TipoNotificacion.Informativa;
    public string Titulo { get; set; } = string.Empty;
    public string? Mensaje { get; set; }
    /// <summary>URL relativa dentro de la plataforma (sin esquema/host); null = sin enlace.</summary>
    public string? Url { get; set; }
    public bool Leida { get; set; }
    public DateTime? LeidaFecha { get; set; }

    public void MarcarLeida(DateTime cuando)
    {
        if (Leida) return;
        Leida = true;
        LeidaFecha = cuando;
    }

    public void MarcarNoLeida()
    {
        Leida = false;
        LeidaFecha = null;
    }
}
