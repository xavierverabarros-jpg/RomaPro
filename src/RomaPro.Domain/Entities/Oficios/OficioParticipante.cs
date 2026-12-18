namespace RomaPro.Domain.Entities.Oficios;

/// <summary>Rol del participante en el oficio.</summary>
public enum RolOficioParticipante
{
    Remitente = 0,
    Destinatario = 1,
}

/// <summary>
/// Participante del oficio: remitente (quién envía) o destinatario (a quién se
/// dirige). Varios por oficio; nombre libre (persona o dependencia) con email
/// opcional para el envío electrónico futuro.
/// </summary>
public class OficioParticipante
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OficioId { get; set; }
    public Oficio Oficio { get; set; } = null!;

    public RolOficioParticipante Rol { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int Orden { get; set; }
}
