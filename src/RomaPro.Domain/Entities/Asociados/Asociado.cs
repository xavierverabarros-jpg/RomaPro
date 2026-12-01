using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Asociados;

public enum TipoPersona { Fisica = 0, Moral = 1 }

public enum EstadoAsociado
{
    Potencial = 0,
    EnHomologacion = 1,
    Activo = 2,
    Suspendido = 3,
    Retirado = 4
}

public class Asociado : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // ASO-0001
    public string RazonSocial { get; set; } = string.Empty;
    public string? NombreComercial { get; set; }
    public string IdentificacionFiscal { get; set; } = string.Empty;
    public TipoPersona TipoPersona { get; set; }
    public EstadoAsociado Estado { get; set; } = EstadoAsociado.Potencial;

    // Contacto / dirección
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public string? Ciudad { get; set; }
    public string? Pais { get; set; }
    public string? Notas { get; set; }

    public DateTime FechaRegistro { get; set; }

    public ICollection<AsociadoTipo> Tipos { get; set; } = new List<AsociadoTipo>();
    public ICollection<DocumentoAsociado> Documentos { get; set; } = new List<DocumentoAsociado>();
    public ICollection<ContactoAsociado> Contactos { get; set; } = new List<ContactoAsociado>();
    public ICollection<Interaccion> Interacciones { get; set; } = new List<Interaccion>();
    public ICollection<EvaluacionProveedor> Evaluaciones { get; set; } = new List<EvaluacionProveedor>();
    public ICollection<Homologacion> Homologaciones { get; set; } = new List<Homologacion>();

    /// <summary>
    /// Máquina de estados del ciclo de vida. Las transiciones Potencial→EnHomologación
    /// y EnHomologación→Activo las orquesta HomologacionService (con checklist cumplido).
    /// </summary>
    public void CambiarEstado(EstadoAsociado nuevo)
    {
        if (Estado == nuevo)
            throw new InvalidOperationException($"El asociado ya se encuentra en estado {nuevo}.");

        var valida = (Estado, nuevo) switch
        {
            (EstadoAsociado.Potencial, EstadoAsociado.EnHomologacion) => true,      // vía homologación
            (EstadoAsociado.Potencial, EstadoAsociado.Activo) => true,              // tipos sin homologación (cliente)
            (EstadoAsociado.EnHomologacion, EstadoAsociado.Activo) => true,         // vía aprobación homologación
            (EstadoAsociado.EnHomologacion, EstadoAsociado.Potencial) => true,      // homologación desechada
            (EstadoAsociado.Activo, EstadoAsociado.Suspendido) => true,
            (EstadoAsociado.Activo, EstadoAsociado.Retirado) => true,
            (EstadoAsociado.Suspendido, EstadoAsociado.Activo) => true,             // reactivación
            (EstadoAsociado.Suspendido, EstadoAsociado.Retirado) => true,
            _ => false
        };

        if (!valida)
            throw new InvalidOperationException($"Transición de estado inválida: {Estado} → {nuevo}.");

        if (nuevo == EstadoAsociado.Retirado)
            throw new InvalidOperationException("El retiro es definitivo: use Retirar() desde Activo/Suspendido.");

        Estado = nuevo;
    }

    public void Retirar()
    {
        if (Estado is not (EstadoAsociado.Activo or EstadoAsociado.Suspendido))
            throw new InvalidOperationException("Solo se puede retirar un asociado Activo o Suspendido.");
        Estado = EstadoAsociado.Retirado; // terminal
    }
}
