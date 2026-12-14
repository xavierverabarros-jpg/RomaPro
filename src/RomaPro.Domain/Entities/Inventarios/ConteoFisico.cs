using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Inventarios;

public enum EstadoConteoFisico { Abierto = 0, Cerrado = 1, Anulado = 2 }

/// <summary>
/// Conteo físico (o cíclico) por bodega. Al abrir fija el stock del sistema por
/// línea (snapshot del kardex al momento del conteo); al cerrar, cada diferencia
/// genera un AjustePositivo/AjusteNegativo con kardex CPP idempotente
/// (ConteoFisicoId en el movimiento marca la idempotencia).
/// </summary>
public class ConteoFisico : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "CON-0001", único absoluto
    public Guid BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;
    public EstadoConteoFisico Estado { get; set; } = EstadoConteoFisico.Abierto;

    /// <summary>Tras cerrar: qué usuario autorizó los ajustes (permiso ConteoCerrar).</summary>
    public string? CerradoPor { get; set; }
    public DateTime? CerradoFecha { get; set; }
    public string? AnuladoPor { get; set; }
    public DateTime? AnuladoFecha { get; set; }
    public string? MotivoAnulacion { get; set; }

    public string? Observaciones { get; set; }

    public ICollection<ConteoFisicoLinea> Lineas { get; set; } = new List<ConteoFisicoLinea>();

    public bool EsVivo() => Estado == EstadoConteoFisico.Abierto;

    public void Cerrar(string usuario, DateTime cuando)
    {
        if (Estado != EstadoConteoFisico.Abierto)
            throw new InvalidOperationException($"Solo un conteo Abierto puede cerrarse (actual: {Estado}).");
        if (Lineas.All(l => l.Anulado))
            throw new InvalidOperationException("El conteo no tiene líneas activas.");
        Estado = EstadoConteoFisico.Cerrado;
        CerradoPor = usuario;
        CerradoFecha = cuando;
    }

    public void Anular(string motivo, string usuario, DateTime cuando)
    {
        if (Estado != EstadoConteoFisico.Abierto)
            throw new InvalidOperationException($"Solo un conteo Abierto puede anularse (actual: {Estado}).");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo de anulación es obligatorio.");
        Estado = EstadoConteoFisico.Anulado;
        AnuladoPor = usuario;
        AnuladoFecha = cuando;
        MotivoAnulacion = motivo.Trim();
    }
}

/// <summary>
/// Línea de conteo: cantidad sistema (fijada al abrir, snapshot) vs cantidad física contada.
/// Sin contar (null) = no participa en el cierre (no genera ajuste).
/// </summary>
public class ConteoFisicoLinea : EntityBase
{
    public Guid ConteoFisicoId { get; set; }
    public ConteoFisico ConteoFisico { get; set; } = null!;
    public Guid ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    /// <summary>Stock del kardex al momento de abrir el conteo (no editable).</summary>
    public decimal CantidadSistema { get; set; }
    /// <summary>Lo contado físicamente; null = sin contar (no genera ajuste al cerrar).</summary>
    public decimal? CantidadFisica { get; set; }
    /// <summary>Fisica − Sistema; calculada al contar.</summary>
    public decimal? Diferencia => CantidadFisica.HasValue ? CantidadFisica.Value - CantidadSistema : null;
    public string? Observaciones { get; set; }

    public void Contar(decimal cantidadFisica, string? observaciones)
    {
        if (cantidadFisica < 0)
            throw new InvalidOperationException("La cantidad física no puede ser negativa.");
        CantidadFisica = cantidadFisica;
        Observaciones = observaciones?.Length > 500 ? observaciones[..500] : observaciones;
    }

    /// <summary>¿Genera ajuste al cerrar? (contada y con diferencia ≠ 0).</summary>
    public bool GeneraAjuste() => CantidadFisica.HasValue && Diferencia != 0;
}
