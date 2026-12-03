using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Inventarios;

/// <summary>Catálogo de categorías de artículos.</summary>
public class ArticuloCategoria : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Catálogo de unidades de medida (Unidad, Caja, Docena, Kg…).</summary>
public class UnidadMedida : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
}
