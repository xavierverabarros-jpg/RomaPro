using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Inventarios;

/// <summary>
/// Artículo del catálogo de inventario. SKU correlativo auto pero editable,
/// con stock mínimo global (base para alertas de reposición futuras).
/// </summary>
public class Articulo : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "ART-0001", único absoluto
    public string Nombre { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public ArticuloCategoria Categoria { get; set; } = null!;
    public int UnidadMedidaId { get; set; }
    public UnidadMedida UnidadMedida { get; set; } = null!;
    public decimal StockMinimo { get; set; }
    public decimal? PrecioReferencia { get; set; }
    public string? ImagenRuta { get; set; }
    public string? ImagenNombre { get; set; }
    public bool Activo { get; set; } = true;

    public void Actualizar(string nombre, decimal stockMinimo, decimal? precioReferencia)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new InvalidOperationException("El nombre del artículo es obligatorio.");
        if (stockMinimo < 0)
            throw new InvalidOperationException("El stock mínimo no puede ser negativo.");
        if (precioReferencia.HasValue && precioReferencia.Value < 0)
            throw new InvalidOperationException("El precio de referencia no puede ser negativo.");
        Nombre = nombre.Trim();
        StockMinimo = stockMinimo;
        PrecioReferencia = precioReferencia;
    }

    public void CambiarEstado(bool activo) => Activo = activo;
}
