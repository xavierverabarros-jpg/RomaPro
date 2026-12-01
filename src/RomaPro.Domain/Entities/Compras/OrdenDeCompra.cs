using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Domain.Entities.Compras;

public enum EstadoOrdenCompra
{
    Emitida = 0, Enviada = 1, RecibidaParcial = 2, Recibida = 3, Anulada = 4
}

/// <summary>
/// Orden de compra emitida desde una requisición Aprobada (relación 1:1 con OC viva).
/// Proveedor obligatorio y validado server-side (Asociado Activo tipo Proveedor).
/// </summary>
public class OrdenDeCompra : EntityBase
{
    public string Codigo { get; set; } = string.Empty;   // "OC-0001", único absoluto
    public Guid RequisicionId { get; set; }
    public Requisicion Requisicion { get; set; } = null!;
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;
    public DateTime FechaOrden { get; set; }
    public decimal MontoTotal { get; set; }
    public EstadoOrdenCompra Estado { get; set; } = EstadoOrdenCompra.Emitida;
    public string? Observaciones { get; set; }

    public string? EnviadaPor { get; set; }
    public DateTime? EnviadaFecha { get; set; }
    public string? RecibidaPor { get; set; }
    public DateTime? RecibidaFecha { get; set; }
    public string? AnuladaPor { get; set; }
    public DateTime? AnuladaFecha { get; set; }
    public string? MotivoAnulacion { get; set; }

    public void Enviar(string usuario, DateTime cuando)
    {
        if (Estado != EstadoOrdenCompra.Emitida)
            throw new InvalidOperationException("Solo una orden Emitida puede marcarse como enviada.");
        Estado = EstadoOrdenCompra.Enviada;
        EnviadaPor = usuario;
        EnviadaFecha = cuando;
    }

    /// <summary>Enviada → RecibidaParcial | Recibida; RecibidaParcial → Recibida.</summary>
    public void MarcarRecibida(bool parcial, string usuario, DateTime cuando)
    {
        if (Estado is EstadoOrdenCompra.Recibida or EstadoOrdenCompra.Anulada)
            throw new InvalidOperationException($"No se puede recibir una orden en estado {Estado}.");
        if (parcial && Estado != EstadoOrdenCompra.Enviada)
            throw new InvalidOperationException("La recepción parcial solo aplica a una orden Enviada.");
        if (!parcial && Estado != EstadoOrdenCompra.Enviada && Estado != EstadoOrdenCompra.RecibidaParcial)
            throw new InvalidOperationException("La recepción completa requiere una orden Enviada o con recepción parcial.");
        Estado = parcial ? EstadoOrdenCompra.RecibidaParcial : EstadoOrdenCompra.Recibida;
        RecibidaPor = usuario;
        RecibidaFecha = cuando;
    }

    public void Anular(string motivo, string usuario, DateTime cuando)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo de anulación es obligatorio.");
        if (Estado is EstadoOrdenCompra.Recibida or EstadoOrdenCompra.Anulada)
            throw new InvalidOperationException($"No se puede anular una orden en estado {Estado}.");
        Estado = EstadoOrdenCompra.Anulada;
        AnuladaPor = usuario;
        AnuladaFecha = cuando;
        MotivoAnulacion = motivo.Trim();
    }
}
