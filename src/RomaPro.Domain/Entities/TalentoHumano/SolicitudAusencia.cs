using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.TalentoHumano;

public enum EstadoSolicitudAusencia
{
    Borrador = 0,
    Pendiente = 1,
    AprobadaPorJefatura = 2,
    Aprobada = 3,
    Rechazada = 4,
    Cancelada = 5
}

/// <summary>
/// Solicitud de ausencia (vacaciones/permiso/licencia) con flujo de 2 pasos:
/// Empleado crea → Jefatura aprueba → RRHH controla y aprueba definitivo.
/// Máquina de estado completa en la entidad (transiciones inválidas lanzan InvalidOperationException).
/// </summary>
public class SolicitudAusencia : EntityBase
{
    public Guid EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public int TipoAusenciaId { get; set; }
    public TipoAusencia TipoAusencia { get; set; } = null!;

    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    /// <summary>(FechaFin - FechaInicio).Days + 1; se fija al crear/editar.</summary>
    public int DiasCalendario { get; set; }

    public string? Motivo { get; set; }
    public string? ObservacionesAprobador { get; set; }
    public EstadoSolicitudAusencia Estado { get; set; } = EstadoSolicitudAusencia.Borrador;

    public string? AprobadaPorJefaturaPor { get; set; }
    public DateTime? AprobadaPorJefaturaFecha { get; set; }
    public string? AprobadaPorRrhhPor { get; set; }
    public DateTime? AprobadaPorRrhhFecha { get; set; }
    public string? MotivoRechazo { get; set; }

    public void FijarDias()
    {
        if (FechaFin < FechaInicio)
            throw new InvalidOperationException("La fecha de fin no puede ser anterior a la de inicio.");
        DiasCalendario = (FechaFin.Date - FechaInicio.Date).Days + 1;
    }

    public void Enviar()
    {
        if (Estado != EstadoSolicitudAusencia.Borrador)
            throw new InvalidOperationException("Solo una solicitud en Borrador puede enviarse.");
        Estado = EstadoSolicitudAusencia.Pendiente;
    }

    public void AprobarPorJefatura(string usuario, DateTime cuando)
    {
        if (Estado != EstadoSolicitudAusencia.Pendiente)
            throw new InvalidOperationException("Solo una solicitud Pendiente puede aprobarse por jefatura.");
        Estado = EstadoSolicitudAusencia.AprobadaPorJefatura;
        AprobadaPorJefaturaPor = usuario;
        AprobadaPorJefaturaFecha = cuando;
    }

    public void AprobarPorRrhh(string usuario, DateTime cuando)
    {
        if (Estado != EstadoSolicitudAusencia.AprobadaPorJefatura)
            throw new InvalidOperationException("Solo una solicitud aprobada por jefatura puede aprobarse por RRHH (no se puede salta el paso 1).");
        Estado = EstadoSolicitudAusencia.Aprobada;
        AprobadaPorRrhhPor = usuario;
        AprobadaPorRrhhFecha = cuando;
    }

    public void Rechazar(string usuario, string motivo, DateTime cuando)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo del rechazo es obligatorio.");
        if (Estado is not (EstadoSolicitudAusencia.Pendiente or EstadoSolicitudAusencia.AprobadaPorJefatura))
            throw new InvalidOperationException($"No se puede rechazar una solicitud en estado {Estado}.");
        Estado = EstadoSolicitudAusencia.Rechazada;
        MotivoRechazo = motivo.Trim();
        ObservacionesAprobador = usuario;
    }

    public void Cancelar(DateTime cuando)
    {
        if (Estado is not (EstadoSolicitudAusencia.Borrador or EstadoSolicitudAusencia.Pendiente))
            throw new InvalidOperationException($"Solo una solicitud en Borrador o Pendiente puede cancelarse (la actual es {Estado}).");
        Estado = EstadoSolicitudAusencia.Cancelada;
    }
}
