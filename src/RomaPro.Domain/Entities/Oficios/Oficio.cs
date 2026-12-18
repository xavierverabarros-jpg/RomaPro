using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Domain.Entities.Oficios;

/// <summary>
/// Oficio de correspondencia formal interna o externa con flujo de estados:
/// Elaboracion → EnRevision → PorFirmar → Emitido → Respondido (Anulado terminal).
/// El responsable de respuesta (oficios recibidos o emitidos que esperan contestación)
/// tiene plazo con alerta de vencimiento integrada al módulo Notificaciones.
/// Repositorio documental: versiones de PDF (con firma electrónica verificada) e
/// historial de seguimiento (bitácora) inmutables.
/// </summary>
public class Oficio : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "{Prefijo}-{año}-{N:4}", único absoluto
    public int SerieId { get; set; }
    public SerieOficio Serie { get; set; } = null!;
    public int TipoOficioId { get; set; }
    public TipoOficio TipoOficio { get; set; } = null!;

    public DireccionOficio Direccion { get; set; } = DireccionOficio.Externa;
    public EstadoOficio Estado { get; set; } = EstadoOficio.Elaboracion;

    public string Asunto { get; set; } = string.Empty;
    public string Destinatario { get; set; } = string.Empty;        // resumen de compatibilidad: primer destinatario
    public string? Dependencia { get; set; }                        // área/departamento clasificador
    public DateTime FechaOficio { get; set; }

    // Participantes: quién o quiénes envían y a quién o quiénes se dirige
    public List<OficioParticipante> Participantes { get; set; } = [];

    // Referencia cruzada: si este oficio responde a otro (respuesta encadenada)
    public Guid? RespondeAOficioId { get; set; }
    public Oficio? RespondeA { get; set; }

    // Responsable de dar respuesta y plazo (alertas)
    public Guid? ResponsableRespuestaId { get; set; }
    public Empleado? ResponsableRespuesta { get; set; }
    public DateTime? PlazoRespuesta { get; set; }
    public DateTime? RespondidaFecha { get; set; }
    public string? ResumenRespuesta { get; set; }

    // Flujo con trazabilidad (CreadoPor/AnuladoPor heredan de EntityBase)
    public string? RevisadoPor { get; set; }
    public DateTime? RevisadoFecha { get; set; }
    public string? ObservacionesRevision { get; set; }
    public string? FirmadoPor { get; set; }
    public DateTime? FirmadoFecha { get; set; }
    public string? EmitidoPor { get; set; }
    public DateTime? EmitidoFecha { get; set; }
    public DateTime? AnuladoFecha { get; set; }
    public string? MotivoAnulacion { get; set; }

    // Repositorio documental: versiones de PDF con historial inmutable
    public List<OficioDocumento> Documentos { get; set; } = [];
    public List<OficioBitacora> Bitacora { get; set; } = [];

    /// <summary>¿El oficio está vivo para edición/flujo? (Anulado es terminal).</summary>
    public bool EsVivo() => Estado != EstadoOficio.Anulado;

    public void EnviarARevision(string usuario, DateTime cuando)
    {
        if (Estado != EstadoOficio.Elaboracion)
            throw new InvalidOperationException($"Solo un oficio en Elaboración puede enviarse a revisión (actual: {Estado}).");
        Estado = EstadoOficio.EnRevision;
        RevisadoPor = null;
        RevisadoFecha = null;
        ObservacionesRevision = null;
        _ = usuario; _ = cuando; // la trazabilidad la da la auditoría; campos para el futuro flujo con firmantes múltiples
    }

    public void AprobarRevision(string usuario, DateTime cuando, string? observaciones = null)
    {
        if (Estado != EstadoOficio.EnRevision)
            throw new InvalidOperationException($"Solo un oficio En Revisión puede aprobarse (actual: {Estado}).");
        Estado = EstadoOficio.PorFirmar;
        RevisadoPor = usuario;
        RevisadoFecha = cuando;
        ObservacionesRevision = observaciones?.Trim();
    }

    /// <summary>Devolver a Elaboración con observaciones (requiere motivo).</summary>
    public void Devolver(string usuario, DateTime cuando, string observaciones)
    {
        if (Estado != EstadoOficio.EnRevision && Estado != EstadoOficio.PorFirmar)
            throw new InvalidOperationException($"Solo un oficio En Revisión o Por Firmar puede devolverse (actual: {Estado}).");
        if (string.IsNullOrWhiteSpace(observaciones))
            throw new InvalidOperationException("Las observaciones de devolución son obligatorias.");
        Estado = EstadoOficio.Elaboracion;
        ObservacionesRevision = observaciones.Trim();
        RevisadoPor = usuario;
        RevisadoFecha = cuando;
    }

    public void Firmar(string usuario, DateTime cuando)
    {
        if (Estado != EstadoOficio.PorFirmar)
            throw new InvalidOperationException($"Solo un oficio Por Firmar puede firmarse (actual: {Estado}).");
        Estado = EstadoOficio.Emitido;
        FirmadoPor = usuario;
        FirmadoFecha = cuando;
        EmitidoPor = usuario;
        EmitidoFecha = cuando;
    }

    /// <summary>Registrar la llegada de la respuesta (cierra el ciclo). Requiere responsable/plazo o emitido.</summary>
    public void RegistrarRespuesta(string resumen, DateTime cuando)
    {
        if (Estado != EstadoOficio.Emitido)
            throw new InvalidOperationException($"Solo un oficio Emitido puede marcarse como Respondido (actual: {Estado}).");
        if (string.IsNullOrWhiteSpace(resumen))
            throw new InvalidOperationException("El resumen de la respuesta es obligatorio.");
        Estado = EstadoOficio.Respondido;
        RespondidaFecha = cuando;
        ResumenRespuesta = resumen.Trim()[..Math.Min(resumen.Trim().Length, 2000)];
    }

    public void Anular(string motivo, string usuario, DateTime cuando)
    {
        if (Estado == EstadoOficio.Anulado)
            throw new InvalidOperationException("El oficio ya está anulado.");
        if (Estado == EstadoOficio.Respondido)
            throw new InvalidOperationException("No se puede anular un oficio ya Respondido (histórico).");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo de anulación es obligatorio.");
        Estado = EstadoOficio.Anulado;
        AnuladoPor = usuario;
        AnuladoFecha = cuando;
        MotivoAnulacion = motivo.Trim();
    }

    public bool EstaVencido(DateTime hoy) =>
        PlazoRespuesta.HasValue && Estado == EstadoOficio.Emitido
        && PlazoRespuesta.Value.Date < hoy.Date;

    public bool PorVencer(DateTime hoy, int dias) =>
        PlazoRespuesta.HasValue && Estado == EstadoOficio.Emitido
        && !EstaVencido(hoy)
        && PlazoRespuesta.Value.Date <= hoy.Date.AddDays(dias);
}
