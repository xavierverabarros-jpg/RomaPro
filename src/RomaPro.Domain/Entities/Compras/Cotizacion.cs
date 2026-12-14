using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Domain.Entities.Compras;

public enum EstadoCotizacion { Solicitada = 0, Recibida = 1, Descartada = 2 }

/// <summary>
/// Cotización de un proveedor para una requisición (1 requisición → N cotizaciones).
/// La adjudicación marca la ganadora; la OC ganadora se emite sobre ella.
/// CostoTotal = Σ(cantidad × precio cotizado), calculado por el servicio al registrar.
/// </summary>
public class Cotizacion : EntityBase
{
    public Guid RequisicionId { get; set; }
    public Requisicion Requisicion { get; set; } = null!;
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;

    public EstadoCotizacion Estado { get; set; } = EstadoCotizacion.Solicitada;

    // Datos de la respuesta del proveedor
    public DateTime? FechaRespuesta { get; set; }
    public int PlazoEntregaDias { get; set; }
    public DateTime? VigenciaHasta { get; set; }
    public string? Observaciones { get; set; }

    public decimal? CostoTotal { get; private set; }

    // Adjudicación
    public bool Adjudicada { get; set; }
    public string? AdjudicadaPor { get; set; }
    public DateTime? AdjudicadaFecha { get; set; }

    public ICollection<CotizacionDetalle> Detalles { get; set; } = new List<CotizacionDetalle>();

    /// <summary>Σ(cantidad × precio). Invocar tras registrar/editar los precios de los detalles.</summary>
    public void RecalcularCosto()
    {
        CostoTotal = Detalles.Where(d => !d.Anulado && d.PrecioCotizado.HasValue)
            .Sum(d => Math.Round(d.Cantidad * d.PrecioCotizado!.Value, 2));
        if (CostoTotal == 0) CostoTotal = null;
    }

    public void RegistrarRespuesta(int plazoEntregaDias, DateTime? vigenciaHasta, string? observaciones, DateTime cuando)
    {
        if (Estado != EstadoCotizacion.Solicitada)
            throw new InvalidOperationException($"Solo una cotización Solicitada puede recibir respuesta (actual: {Estado}).");
        if (plazoEntregaDias < 0)
            throw new InvalidOperationException("El plazo de entrega no puede ser negativo.");
        Estado = EstadoCotizacion.Recibida;
        FechaRespuesta = cuando;
        PlazoEntregaDias = plazoEntregaDias;
        VigenciaHasta = vigenciaHasta;
        Observaciones = observaciones?.Length > 1000 ? observaciones[..1000] : observaciones;
    }

    public void Descartar()
    {
        if (Adjudicada)
            throw new InvalidOperationException("No se puede descartar una cotización adjudicada.");
        if (Estado == EstadoCotizacion.Recibida && Detalles.Any(d => !d.Anulado && d.PrecioCotizado.HasValue))
            Estado = EstadoCotizacion.Descartada;
        else
            throw new InvalidOperationException("Solo se descarta una cotización con precios recibidos (las solicitadas sin respuesta simplemente se anulan).");
    }

    public void Adjudicar(string usuario, DateTime cuando)
    {
        if (Estado != EstadoCotizacion.Recibida)
            throw new InvalidOperationException("Solo una cotización Recibida puede adjudicarse.");
        if (!Detalles.Any(d => !d.Anulado && d.PrecioCotizado.HasValue))
            throw new InvalidOperationException("La cotización no tiene precios registrados.");
        Adjudicada = true;
        AdjudicadaPor = usuario;
        AdjudicadaFecha = cuando;
    }
}

/// <summary>
/// Precio cotizado por ítem de la requisición. Cantidad = la del ítem (copiada al
/// crear para congelar el historial); el proveedor solo cotiza precio.
/// </summary>
public class CotizacionDetalle : EntityBase
{
    public Guid CotizacionId { get; set; }
    public Cotizacion Cotizacion { get; set; } = null!;
    public Guid RequisicionItemId { get; set; }
    public RequisicionItem RequisicionItem { get; set; } = null!;
    /// <summary>Cantidad del ítem congelada al crear la cotización.</summary>
    public decimal Cantidad { get; set; }
    /// <summary>Precio unitario cotizado; null mientras no responde el proveedor.</summary>
    public decimal? PrecioCotizado { get; set; }
}
