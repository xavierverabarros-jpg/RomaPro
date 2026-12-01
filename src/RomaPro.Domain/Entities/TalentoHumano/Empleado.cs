using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.TalentoHumano;

public enum EstadoEmpleado { Activo = 0, Inactivo = 1, Retirado = 2 }

/// <summary>
/// Expediente del colaborador. Vinculado a un usuario de plataforma (UsuarioId)
/// para habilitar el autoservicio: un usuario = un empleado vivo.
/// </summary>
public class Empleado : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "EMP-0001", único absoluto
    public string UsuarioId { get; set; } = string.Empty;           // FK Identity (string)
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string DocumentoIdentidad { get; set; } = string.Empty;
    public DateTime FechaNacimiento { get; set; }
    public DateTime FechaIngreso { get; set; }

    public int AreaId { get; set; }
    public Area Area { get; set; } = null!;
    public int CargoId { get; set; }
    public Cargo Cargo { get; set; } = null!;
    public Guid? JefeId { get; set; }
    public Empleado? Jefe { get; set; }

    public string? Telefono { get; set; }
    public string? Notas { get; set; }
    public EstadoEmpleado Estado { get; set; } = EstadoEmpleado.Activo;

    public ICollection<Contrato> Contratos { get; set; } = new List<Contrato>();
    public ICollection<DocumentoEmpleado> Documentos { get; set; } = new List<DocumentoEmpleado>();
    public ICollection<SolicitudAusencia> SolicitudesAusencia { get; set; } = new List<SolicitudAusencia>();

    public string NombreCompleto => $"{Nombres} {Apellidos}";

    /// <summary>
    /// Máquina de estado: Activo↔Inactivo, Activo→Retirado (terminal, igual que Asociado).
    /// </summary>
    public void CambiarEstado(EstadoEmpleado nuevo)
    {
        if (Estado == nuevo)
            throw new InvalidOperationException($"El empleado ya se encuentra en estado {nuevo}.");

        var valida = (Estado, nuevo) switch
        {
            (EstadoEmpleado.Activo, EstadoEmpleado.Inactivo) => true,
            (EstadoEmpleado.Activo, EstadoEmpleado.Retirado) => true,
            (EstadoEmpleado.Inactivo, EstadoEmpleado.Activo) => true,
            _ => false
        };

        if (!valida)
            throw new InvalidOperationException($"Transición de estado inválida: {Estado} → {nuevo}.");

        Estado = nuevo;
    }

    /// <summary>Años completos de servicio a la fecha indicada.</summary>
    public int AniosServicio(DateTime hoy) => hoy.Year - FechaIngreso.Year
        + (hoy.Date < FechaIngreso.AddYears(hoy.Year - FechaIngreso.Year) ? -1 : 0);
}
