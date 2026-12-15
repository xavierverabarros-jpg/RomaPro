using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Compras;

public enum EstadoFacturaOC { Registrada = 0, Conciliada = 1, EnDiscrepancia = 2, Anulada = 3 }

/// <summary>
/// Factura del proveedor contra una OC. La conciliación es automática al registrar:
/// compara el monto facturado contra el monto de la OC y lo recibido (acumulado de
/// recepciones). Diferencia dentro de la tolerancia → Conciliada; fuera → EnDiscrepancia
/// (requiere decisión manual: aceptar discrepancia o anular). Adjunto con IFileStorage.
/// </summary>
public class FacturaOC : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "FAC-0001", único absoluto
    public Guid OrdenCompraId { get; set; }
    public OrdenDeCompra OrdenCompra { get; set; } = null!;

    public string NumeroFactura { get; set; } = string.Empty;       // número según el proveedor
    public DateTime FechaFactura { get; set; }
    public decimal MontoFacturado { get; set; }
    /// <summary>Condición de pago (texto libre: contado, 30 días, etc.).</summary>
    public string? CondicionPago { get; set; }
    public string? Observaciones { get; set; }

    public EstadoFacturaOC Estado { get; set; } = EstadoFacturaOC.Registrada;

    // Resultado de la conciliación automática (calculado al registrar)
    public decimal? MontoOC { get; set; }
    public decimal? MontoRecibidoValorizado { get; set; }
    public decimal? Diferencia { get; set; }
    public string? ComentarioConciliacion { get; set; }
    public string? ConciliadaPor { get; set; }
    public DateTime? ConciliadaFecha { get; set; }

    public string? AnuladaPor { get; set; }
    public DateTime? AnuladaFecha { get; set; }
    public string? MotivoAnulacion { get; set; }

    // Adjunto (PDF/xml de la factura) con IFileStorage
    public string? NombreArchivo { get; set; }
    public string? RutaAlmacenada { get; set; }
    public long TamanoBytes { get; set; }

    /// <summary>Reglas de conciliación montadas en la entidad (pura y testeable).</summary>
    public void Conciliar(decimal montoOC, decimal montoRecibidoValorizado, decimal tolerancia,
        string usuario, DateTime cuando)
    {
        if (Estado != EstadoFacturaOC.Registrada)
            throw new InvalidOperationException($"Solo una factura Registrada puede conciliarse (actual: {Estado}).");
        MontoOC = montoOC;
        MontoRecibidoValorizado = montoRecibidoValorizado;
        Diferencia = Math.Round(MontoFacturado - montoOC, 2);
        ConciliadaPor = usuario;
        ConciliadaFecha = cuando;
        Estado = Math.Abs(Diferencia.Value) <= tolerancia
            ? EstadoFacturaOC.Conciliada
            : EstadoFacturaOC.EnDiscrepancia;
    }

    /// <summary>Decisión manual sobre una discrepancia (aceptarla concilia con comentario).</summary>
    public void AceptarDiscrepancia(string comentario, string usuario, DateTime cuando)
    {
        if (Estado != EstadoFacturaOC.EnDiscrepancia)
            throw new InvalidOperationException($"Solo una factura EnDiscrepancia acepta la decisión (actual: {Estado}).");
        if (string.IsNullOrWhiteSpace(comentario))
            throw new InvalidOperationException("El comentario de la discrepancia es obligatorio (justifica el pago).");
        Estado = EstadoFacturaOC.Conciliada;
        ComentarioConciliacion = comentario.Trim();
        ConciliadaPor = usuario;
        ConciliadaFecha = cuando;
    }

    public void Anular(string motivo, string usuario, DateTime cuando)
    {
        if (Estado == EstadoFacturaOC.Anulada)
            throw new InvalidOperationException("La factura ya está anulada.");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo de anulación es obligatorio.");
        Estado = EstadoFacturaOC.Anulada;
        AnuladaPor = usuario;
        AnuladaFecha = cuando;
        MotivoAnulacion = motivo.Trim();
    }

    public bool EsViva() => Estado != EstadoFacturaOC.Anulada;
}
