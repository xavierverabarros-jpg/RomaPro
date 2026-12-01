using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Asociados;

public class ContactoAsociado : EntityBase
{
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;
    public string? Cargo { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public bool EsPrincipal { get; set; }

    public ICollection<Interaccion> Interacciones { get; set; } = new List<Interaccion>();
}

public enum TipoInteraccion { Llamada = 0, Email = 1, Reunion = 2, Visita = 3, Otro = 4 }

public class Interaccion : EntityBase
{
    public Guid AsociadoId { get; set; }
    public Asociado Asociado { get; set; } = null!;

    public Guid? ContactoId { get; set; }
    public ContactoAsociado? Contacto { get; set; }

    public DateTime Fecha { get; set; }
    public TipoInteraccion Tipo { get; set; }
    public string Resumen { get; set; } = string.Empty;
    public string RegistradaPor { get; set; } = string.Empty;
}
