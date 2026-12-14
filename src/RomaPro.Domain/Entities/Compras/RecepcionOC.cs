using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Domain.Entities.Compras;

/// <summary>
/// Recepción detallada de una OC: cantidades recibidas por ítem (parciales permitidas,
/// tope por excedente configurable en validación del servicio). Cada recepción genera
/// ingresos a Inventarios por los ítems con ArticuloId (idempotente por RecepcionId en
/// el movimiento). El estado de la OC avanza según el acumulado (RecibidaParcial/Recibida).
/// </summary>
public class RecepcionOC : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "REC-0001", único absoluto
    public Guid OrdenCompraId { get; set; }
    public OrdenDeCompra OrdenCompra { get; set; } = null!;
    public DateTime FechaRecepcion { get; set; }
    public string? DocumentoProveedor { get; set; }                 // guía/factura de entrega del proveedor
    public string? Observaciones { get; set; }
    public string RegistradoPor { get; set; } = string.Empty;

    public Guid? BodegaDestinoId { get; set; }                       // bodega donde entra el stock (default principal)
    public Bodega? BodegaDestino { get; set; }

    public ICollection<RecepcionOCLinea> Lineas { get; set; } = new List<RecepcionOCLinea>();
}

/// <summary>Cantidad recibida de un ítem en esta recepción. 0 = el ítem no vino en esta entrega.</summary>
public class RecepcionOCLinea : EntityBase
{
    public Guid RecepcionOCId { get; set; }
    public RecepcionOC RecepcionOC { get; set; } = null!;
    public Guid RequisicionItemId { get; set; }
    public RequisicionItem RequisicionItem { get; set; } = null!;
    /// <summary>Cantidad pedida (copiada del ítem para el historial).</summary>
    public decimal CantidadPedida { get; set; }
    /// <summary>Recibida en esta entrega (0 permitido).</summary>
    public decimal CantidadRecibida { get; set; }
    /// <summary>Costo unitario real de esta entrega (default: estimado del ítem; alimenta el CPP).</summary>
    public decimal? CostoUnitarioReal { get; set; }
    public string? Observaciones { get; set; }
}
