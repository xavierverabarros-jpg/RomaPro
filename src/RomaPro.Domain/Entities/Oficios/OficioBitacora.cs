namespace RomaPro.Domain.Entities.Oficios;

/// <summary>
/// Bitácora de seguimiento del oficio (repositorio documental): cada evento con
/// usuario y fecha. Complementa la auditoría global con el hilo narrativo del
/// documento: creación, versiones (subida/reemplazo/retiro con hash), flujo de
/// estados y descargas (quién y cuándo).
/// </summary>
public class OficioBitacora
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OficioId { get; set; }
    public Oficio Oficio { get; set; } = null!;

    public DateTime Fecha { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;      // clave corta (p.ej. "DocumentoSubido")
    public string Detalle { get; set; } = string.Empty;     // descripción legible

    public static OficioBitacora Crear(Guid oficioId, string usuario, string evento, string detalle, DateTime cuando) =>
        new() { OficioId = oficioId, Usuario = usuario, Evento = evento, Detalle = detalle, Fecha = cuando };

    /// <summary>Vincula el evento al oficio (navegación requerida para el tracking de EF).</summary>
    public void Vincular(Oficio oficio) => Oficio = oficio;
}
