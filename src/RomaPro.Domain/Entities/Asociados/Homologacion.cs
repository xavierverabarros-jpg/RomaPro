using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Asociados;

/// <summary>Plantilla de checklist de homologación por tipo de asociado.</summary>
public class ChecklistPlantilla : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public int TipoAsociadoId { get; set; }
    public TipoAsociado TipoAsociado { get; set; } = null!;

    public ICollection<ChecklistPlantillaItem> Items { get; set; } = new List<ChecklistPlantillaItem>();
}

public class ChecklistPlantillaItem : CatalogoBase
{
    public int ChecklistPlantillaId { get; set; }
    public ChecklistPlantilla ChecklistPlantilla { get; set; } = null!;

    public string Descripcion { get; set; } = string.Empty;
    public bool Obligatorio { get; set; }
    public int Orden { get; set; }
    /// <summary>Tipo de documento que satisface el ítem (opcional).</summary>
    public int? TipoDocumentoId { get; set; }
    public TipoDocumento? TipoDocumento { get; set; }
}

public enum EstadoHomologacion { EnProceso = 0, Aprobada = 1, Rechazada = 2, Desechada = 3 }

/// <summary>Instancia del proceso de homologación de un asociado.</summary>
public class Homologacion : EntityBase
{
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;

    public int ChecklistPlantillaId { get; set; }
    public ChecklistPlantilla ChecklistPlantilla { get; set; } = null!;

    public EstadoHomologacion Estado { get; set; } = EstadoHomologacion.EnProceso;
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaCierre { get; set; }
    public string? ResueltaPor { get; set; }
    public string? Observaciones { get; set; }

    public ICollection<HomologacionItem> Items { get; set; } = new List<HomologacionItem>();
}

public class HomologacionItem : EntityBase
{
    public Guid HomologacionId { get; set; }
    public Homologacion Homologacion { get; set; } = null!;

    public int PlantillaItemId { get; set; }
    public ChecklistPlantillaItem PlantillaItem { get; set; } = null!;

    public bool Cumplido { get; set; }
    /// <summary>Documento del expediente que acredita el cumplimiento (opcional).</summary>
    public Guid? DocumentoAsociadoId { get; set; }
    public DocumentoAsociado? Documento { get; set; }
    public string? Observaciones { get; set; }
}
