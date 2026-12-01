using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.TalentoHumano;

public enum EstadoContrato { Vigente = 0, Vencido = 1, Finalizado = 2, Anulado = 3 }

/// <summary>
/// Contrato laboral del empleado. La primera fila Vigente es el contrato activo.
/// Archivo adjunto opcional guardado con el mismo IFileStorage (ruta GUID).
/// </summary>
public class Contrato : EntityBase
{
    public Guid EmpleadoId { get; set; }
    public Empleado Empleado { get; set; } = null!;

    public int TipoContratoId { get; set; }
    public TipoContrato TipoContrato { get; set; } = null!;

    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }                          // null si indefinido
    public decimal Salario { get; set; }
    public EstadoContrato Estado { get; set; } = EstadoContrato.Vigente;

    public string? NombreArchivo { get; set; }
    public string? RutaAlmacenada { get; set; }
    public long TamanoBytes { get; set; }

    public void Finalizar()
    {
        if (Estado != EstadoContrato.Vigente)
            throw new InvalidOperationException("Solo un contrato Vigente puede finalizarse.");
        Estado = EstadoContrato.Finalizado;
    }

    public void Anular()
    {
        if (Estado != EstadoContrato.Vigente)
            throw new InvalidOperationException("Solo un contrato Vigente puede anularse.");
        Estado = EstadoContrato.Anulado;
    }

    /// <summary>Transición lazy Vigente→Vencido (invocada al consultar alertas).</summary>
    public void MarcarVencido(DateTime hoy)
    {
        if (Estado == EstadoContrato.Vigente && EstaVencido(hoy))
            Estado = EstadoContrato.Vencido;
    }

    public bool EstaVencido(DateTime hoy) =>
        FechaFin.HasValue && FechaFin.Value.Date < hoy.Date && Estado == EstadoContrato.Vigente;

    public bool PorVencer(DateTime hoy, int dias) =>
        FechaFin.HasValue && Estado == EstadoContrato.Vigente
        && FechaFin.Value.Date >= hoy.Date && FechaFin.Value.Date <= hoy.Date.AddDays(dias);
}
