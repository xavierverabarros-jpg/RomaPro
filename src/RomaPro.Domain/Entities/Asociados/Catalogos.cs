using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Asociados;

/// <summary>
/// Entidad base para CATÁLOGOS con clave entera compacta (tipos de asociado/documento,
/// plantillas de checklist). Los registros de negocio (Asociado, Documento, etc.) usan Guid.
/// </summary>
public abstract class CatalogoBase
{
    public int Id { get; set; }
    public string? CreadoPor { get; set; }
    public DateTime FechaCreacion { get; set; }
    public string? ModificadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public bool Anulado { get; set; }
    public string? AnuladoPor { get; set; }
    public DateTime? FechaAnulacion { get; set; }
}

/// <summary>Catálogo: Proveedor, Cliente, Aliado, Transportista, Contratista.</summary>
public class TipoAsociado : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool RequiereHomologacion { get; set; }
}

/// <summary>M:N explícita: un asociado puede ser Proveedor y Cliente a la vez.</summary>
public class AsociadoTipo
{
    public Guid AsociadoId { get; set; }
    public int TipoAsociadoId { get; set; }
    public TipoAsociado TipoAsociado { get; set; } = null!;
}

/// <summary>Catálogo de tipos de documento legal con reglas de vigencia.</summary>
public class TipoDocumento : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public bool ExigeVencimiento { get; set; }
    /// <summary>Vigencia por defecto en meses (0 = sin vigencia).</summary>
    public int VigenciaMesesDefecto { get; set; }
}
