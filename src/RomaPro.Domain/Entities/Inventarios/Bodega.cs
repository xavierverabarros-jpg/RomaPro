using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Inventarios;

/// <summary>Bodega de almacenamiento con ubicaciones (pasillo/estante/nivel).</summary>
public class Bodega : EntityBase
{
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    /// <summary>Destino por defecto de los ingresos automáticos desde Compras.</summary>
    public bool EsPrincipal { get; set; }

    public ICollection<BodegaUbicacion> Ubicaciones { get; set; } = new List<BodegaUbicacion>();
}

/// <summary>Ubicación dentro de una bodega (línea hija, borrado físico al editar).</summary>
public class BodegaUbicacion : EntityBase
{
    public Guid BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;

    public string Codigo { get; set; } = string.Empty;              // "A-01-1", único por bodega
    public string? Pasillo { get; set; }
    public string? Estante { get; set; }
    public string? Nivel { get; set; }
    public string? Descripcion { get; set; }
}
