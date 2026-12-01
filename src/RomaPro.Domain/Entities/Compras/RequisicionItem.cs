using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Compras;

/// <summary>Línea de detalle de la requisición. Sin valor de auditoría propio: se borra físicamente al editar.</summary>
public class RequisicionItem : EntityBase
{
    public Guid RequisicionId { get; set; }
    public Requisicion Requisicion { get; set; } = null!;

    public string Descripcion { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitarioEstimado { get; set; }
    public int Orden { get; set; }

    public decimal Subtotal => Math.Round(Cantidad * PrecioUnitarioEstimado, 2);
}
