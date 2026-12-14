using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Oficios;

public enum DireccionOficio { Interna = 0, Externa = 1 }

public enum EstadoOficio
{
    Elaboracion = 0,   // editable por el autor
    EnRevision = 1,    // revisor valida contenido
    PorFirmar = 2,     // espera firma (flujo físico/digital fuera del sistema)
    Emitido = 3,       // enviado al destinatario
    Respondido = 4,    // llegó la respuesta y se archivó
    Anulado = 5
}

/// <summary>
/// Serie de numeración de oficios (ej. "OFI", "COM-EXT"). Cada serie lleva su
/// correlativo independiente; el código se forma {Prefijo}-{año}-{N:4}.
/// </summary>
public class SerieOficio : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
    public string Prefijo { get; set; } = string.Empty;             // ej. "OFI"
    /// <summary>Último número usado en el año actual (para el correlativo por serie).</summary>
    public int UltimoNumero { get; set; }
}

/// <summary>Catálogo de tipos de oficio (Circular, Solicitud, Notificación, Invitación…).</summary>
public class TipoOficio : CatalogoBase
{
    public string Nombre { get; set; } = string.Empty;
}
