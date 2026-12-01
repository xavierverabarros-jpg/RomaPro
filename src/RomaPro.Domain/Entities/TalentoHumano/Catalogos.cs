using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.TalentoHumano;

/// <summary>Catálogo: área organizacional con jerarquía opcional.</summary>
public class Area : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int? PadreId { get; set; }
    public Area? Padre { get; set; }
}

/// <summary>Catálogo: puesto de trabajo.</summary>
public class Cargo : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
}

/// <summary>Catálogo: tipos de contrato.</summary>
public class TipoContrato : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Contrato sin fecha de fin.</summary>
    public bool EsIndefinido { get; set; }
}

/// <summary>Catálogo: tipos de documento del expediente del empleado.</summary>
public class TipoDocumentoEmpleado : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public bool ExigeVencimiento { get; set; }
    /// <summary>Vigencia por defecto en meses (0 = sin vigencia).</summary>
    public int VigenciaMesesDefecto { get; set; }
}

/// <summary>Catálogo: tipos de ausencia.</summary>
public class TipoAusencia : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Solo Vacaciones: descuenta del saldo anual.</summary>
    public bool DescuentaVacaciones { get; set; }
    public bool RequiereAprobacionJefatura { get; set; }
    /// <summary>Ej. licencia médica exige certificado adjunto.</summary>
    public bool RequiereDocumentoSoporte { get; set; }
}

/// <summary>Configuración del módulo (una fila activa, Nombre = "Default").</summary>
public class ConfiguracionTalento : CatalogoBase
{
    public string Nombre { get; set; } = "Default";
    public int DiasVacacionesPorAno { get; set; } = 15;
    public int DiasAlertaVencimiento { get; set; } = 30;
}
