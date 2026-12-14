using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Inventarios;

public enum TipoMovimientoInventario
{
    Ingreso = 1, Egreso = 2, Transferencia = 3, AjustePositivo = 4, AjusteNegativo = 5
}

public static class TipoMovimientoInventarioExt
{
    public static bool EsEntrada(this TipoMovimientoInventario t) =>
        t is TipoMovimientoInventario.Ingreso or TipoMovimientoInventario.AjustePositivo;
    public static bool EsSalida(this TipoMovimientoInventario t) =>
        t is TipoMovimientoInventario.Egreso or TipoMovimientoInventario.Transferencia or TipoMovimientoInventario.AjusteNegativo;
}

/// <summary>
/// Movimiento de inventario. El costo de las salidas SIEMPRE lo determina el CPP
/// vigente (CalculadoraCpp); el input no acepta costo en salidas.
/// </summary>
public class MovimientoInventario : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "MOV-0001", único absoluto
    public TipoMovimientoInventario Tipo { get; set; }
    public Guid ArticuloId { get; set; }
    public Articulo Articulo { get; set; } = null!;
    public Guid BodegaId { get; set; }
    public Bodega Bodega { get; set; } = null!;
    public Guid? BodegaDestinoId { get; set; }                       // solo Transferencia
    public Bodega? BodegaDestino { get; set; }
    public decimal Cantidad { get; set; }
    public decimal? CostoUnitario { get; set; }                      // obligatorio en entradas; null en salidas
    public string? DocumentoOrigen { get; set; }                     // ej. "OC-0001"
    public string? Observaciones { get; set; }
    public string RegistradoPor { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    /// <summary>Trazabilidad + idempotencia del ingreso automático desde Compras.</summary>
    public Guid? OrdenCompraId { get; set; }
    /// <summary>Trazabilidad + idempotencia del egreso automático desde Mantenimiento.</summary>
    public Guid? OrdenTrabajoId { get; set; }
    /// <summary>Trazabilidad + idempotencia de los ajustes generados por un conteo físico.</summary>
    public Guid? ConteoFisicoId { get; set; }

    // ── Trazabilidad por lote/serie (opcional; para insumos con vencimiento o activos seriados) ──
    public string? Lote { get; set; }
    public string? NumeroSerie { get; set; }
    public DateTime? FechaVencimiento { get; set; }

    /// <summary>Fábrica validada: construye el movimiento aplicando las reglas de dominio.</summary>
    public static MovimientoInventario Crear(TipoMovimientoInventario tipo, Guid articuloId,
        Guid bodegaId, Guid? bodegaDestinoId, decimal cantidad, decimal? costoUnitario,
        string? documentoOrigen, string? observaciones, string registradoPor, DateTime fecha,
        string? lote = null, string? numeroSerie = null, DateTime? fechaVencimiento = null)
    {
        if (cantidad <= 0)
            throw new InvalidOperationException("La cantidad debe ser mayor que cero.");

        var esTransferencia = tipo == TipoMovimientoInventario.Transferencia;
        if (esTransferencia)
        {
            if (bodegaDestinoId is null)
                throw new InvalidOperationException("La transferencia requiere una bodega destino.");
            if (bodegaDestinoId == bodegaId)
                throw new InvalidOperationException("La transferencia requiere una bodega destino distinta a la origen.");
        }
        else if (bodegaDestinoId is not null)
        {
            throw new InvalidOperationException("La bodega destino solo aplica a transferencias.");
        }

        var esEntrada = tipo.EsEntrada();
        if (esEntrada)
        {
            if (costoUnitario is null || costoUnitario.Value < 0)
                throw new InvalidOperationException("Los ingresos y ajustes positivos requieren un costo unitario (>= 0).");
        }
        else if (costoUnitario is not null)
        {
            // El costo de las salidas lo determina el CPP vigente, no el usuario
            throw new InvalidOperationException("El costo de las salidas se calcula con el costo promedio vigente; no se acepta costo manual.");
        }

        // Número de serie solo tiene sentido unitario (cantidad 1) — regla de negocio
        if (!string.IsNullOrWhiteSpace(numeroSerie) && cantidad != 1)
            throw new InvalidOperationException("El número de serie solo aplica a movimientos de cantidad 1.");

        return new MovimientoInventario
        {
            Tipo = tipo,
            ArticuloId = articuloId,
            BodegaId = bodegaId,
            BodegaDestinoId = esTransferencia ? bodegaDestinoId : null,
            Cantidad = cantidad,
            CostoUnitario = esEntrada ? costoUnitario : null,
            DocumentoOrigen = documentoOrigen?.Trim(),
            Observaciones = observaciones?.Length > 500 ? observaciones[..500] : observaciones,
            RegistradoPor = registradoPor,
            Fecha = fecha,
            Lote = Truncar(lote, 50),
            NumeroSerie = Truncar(numeroSerie, 80),
            FechaVencimiento = fechaVencimiento
        };
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);
}
