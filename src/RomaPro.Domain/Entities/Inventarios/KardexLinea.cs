using RomaPro.Domain.Common;

namespace RomaPro.Domain.Entities.Inventarios;

/// <summary>
/// Línea del kardex valorizado por artículo+bodega (CPP). Secuencia ordenada por
/// (ArticuloId, BodegaId, Fecha, Id). Transferencias generan 2 líneas.
/// </summary>
public class KardexLinea : EntityBase
{
    public Guid MovimientoId { get; set; }
    public MovimientoInventario Movimiento { get; set; } = null!;
    public Guid ArticuloId { get; set; }
    public Guid BodegaId { get; set; }
    public DateTime Fecha { get; set; }
    public TipoMovimientoInventario Tipo { get; set; }

    public decimal Entrada { get; set; }
    public decimal Salida { get; set; }
    public decimal CostoUnitario { get; set; }                       // CPP aplicado
    public decimal CostoTotal { get; set; }

    public decimal SaldoCantidad { get; set; }
    public decimal SaldoValor { get; set; }
    public decimal CostoPromedio { get; set; }

    public string? DocumentoOrigen { get; set; }

    // Copia de la trazabilidad lote/serie del movimiento (consulta sin join)
    public string? Lote { get; set; }
    public string? NumeroSerie { get; set; }
    public DateTime? FechaVencimiento { get; set; }
}

/// <summary>
/// Calculadora pura del costo promedio ponderado (testeable sin BD).
/// Todos los valores se redondean a 2 decimales; el saldo valor nunca queda negativo.
/// </summary>
public static class CalculadoraCpp
{
    public static (decimal CostoPromedio, decimal SaldoCantidad, decimal SaldoValor) AplicarEntrada(
        decimal saldoCantidad, decimal saldoValor, decimal cantidad, decimal costoUnitario)
    {
        if (cantidad <= 0) throw new InvalidOperationException("La cantidad debe ser mayor que cero.");
        if (costoUnitario < 0) throw new InvalidOperationException("El costo unitario no puede ser negativo.");

        var nuevoSaldoCantidad = saldoCantidad + cantidad;
        var costoTotalEntrada = Math.Round(cantidad * costoUnitario, 2);
        var nuevoSaldoValor = saldoValor + costoTotalEntrada;

        // Stock en cero (o redondeo a 0): reinicia CPP al costo de esta entrada
        var cpp = nuevoSaldoCantidad <= 0
            ? costoUnitario
            : Math.Round(nuevoSaldoValor / nuevoSaldoCantidad, 2);

        return (cpp, nuevoSaldoCantidad, nuevoSaldoValor);
    }

    public static (decimal CostoUnitario, decimal CostoTotal, decimal SaldoCantidad, decimal SaldoValor) AplicarSalida(
        decimal saldoCantidad, decimal saldoValor, decimal cppVigente, decimal cantidad)
    {
        if (cantidad <= 0) throw new InvalidOperationException("La cantidad debe ser mayor que cero.");
        if (cantidad > saldoCantidad)
            throw new InvalidOperationException(
                $"Stock insuficiente: disponible {saldoCantidad}, requerido {cantidad}.");

        var costoUnitario = saldoCantidad <= 0 ? 0 : cppVigente;
        var costoTotal = Math.Round(cantidad * costoUnitario, 2);
        var nuevoSaldoCantidad = saldoCantidad - cantidad;
        var nuevoSaldoValor = Math.Max(0, saldoValor - costoTotal);

        return (costoUnitario, costoTotal, nuevoSaldoCantidad, nuevoSaldoValor);
    }
}
