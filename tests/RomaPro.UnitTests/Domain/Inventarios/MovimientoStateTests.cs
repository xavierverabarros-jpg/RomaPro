using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.UnitTests.Domain.Inventarios;

public class MovimientoStateTests
{
    private static readonly Guid Articulo = Guid.NewGuid();
    private static readonly Guid BodegaA = Guid.NewGuid();
    private static readonly Guid BodegaB = Guid.NewGuid();

    [Fact]
    public void Transferencia_SinDestino_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Transferencia, Articulo, BodegaA, null, 5, null, null, null, "u", DateTime.UtcNow));
    }

    [Fact]
    public void Transferencia_MismaBodega_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Transferencia, Articulo, BodegaA, BodegaA, 5, null, null, null, "u", DateTime.UtcNow));
    }

    [Fact]
    public void Transferencia_Valida_SeCrea()
    {
        var m = MovimientoInventario.Crear(
            TipoMovimientoInventario.Transferencia, Articulo, BodegaA, BodegaB, 5, null, null, null, "u", DateTime.UtcNow);
        Assert.Equal(BodegaB, m.BodegaDestinoId);
        Assert.Null(m.CostoUnitario);
    }

    [Fact]
    public void NoTransferencia_ConDestino_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Articulo, BodegaA, BodegaB, 5, 10m, null, null, "u", DateTime.UtcNow));
    }

    [Fact]
    public void Cantidad_Cero_ONegativa_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Articulo, BodegaA, null, 0, 10m, null, null, "u", DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Articulo, BodegaA, null, -5, 10m, null, null, "u", DateTime.UtcNow));
    }

    [Fact]
    public void Ingreso_SinCosto_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Articulo, BodegaA, null, 5, null, null, null, "u", DateTime.UtcNow));
    }

    [Fact]
    public void Salida_ConCostoManual_Lanza()
    {
        // El costo de las salidas lo determina el CPP, no el usuario
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Egreso, Articulo, BodegaA, null, 5, 10m, null, null, "u", DateTime.UtcNow));
    }

    [Fact]
    public void Egreso_SinCosto_SeCrea()
    {
        var m = MovimientoInventario.Crear(
            TipoMovimientoInventario.Egreso, Articulo, BodegaA, null, 5, null, null, null, "u", DateTime.UtcNow);
        Assert.Null(m.CostoUnitario);
    }
}

public class CalculadoraCppTests
{
    [Fact]
    public void IngresoInicial_CPP_IgualCosto()
    {
        var (cpp, saldoCant, saldoValor) = CalculadoraCpp.AplicarEntrada(0, 0, 10, 25m);
        Assert.Equal(25m, cpp);
        Assert.Equal(10, saldoCant);
        Assert.Equal(250m, saldoValor);
    }

    [Fact]
    public void IngresoSobreStock_Promedia()
    {
        // (10u × 10 + 5u × 25) / 15 = 15.00
        var (cpp, saldoCant, _) = CalculadoraCpp.AplicarEntrada(10, 100m, 5, 25m);
        Assert.Equal(15m, cpp);
        Assert.Equal(15, saldoCant);
    }

    [Fact]
    public void Redondeo_CPP_DosDecimales()
    {
        // (3×10 + 2×3.33) / 5 = 36.66/5 = 7.332 → 7.33
        var (cpp, _, saldoValor) = CalculadoraCpp.AplicarEntrada(3, 30m, 2, 3.33m);
        Assert.Equal(7.33m, cpp);
        Assert.Equal(36.66m, saldoValor);
    }

    [Fact]
    public void Ingreso_TrasStockCero_ReiniciaCPP()
    {
        var (cpp, _, _) = CalculadoraCpp.AplicarEntrada(0, 0, 7, 12.5m);
        Assert.Equal(12.5m, cpp);
    }

    [Fact]
    public void Salida_MayorASaldo_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => CalculadoraCpp.AplicarSalida(5, 100m, 20m, 6));
    }

    [Fact]
    public void Salida_UsaCPPVigente_YNoDejaSaldoNegativo()
    {
        var (cu, costoTotal, saldoCant, saldoValor) = CalculadoraCpp.AplicarSalida(10, 150m, 15m, 4);
        Assert.Equal(15m, cu);
        Assert.Equal(60m, costoTotal);
        Assert.Equal(6, saldoCant);
        Assert.Equal(90m, saldoValor);
    }

    [Fact]
    public void Salida_Total_DejaSaldoCero()
    {
        var (cu, _, saldoCant, saldoValor) = CalculadoraCpp.AplicarSalida(10, 150m, 15m, 10);
        Assert.Equal(0, saldoCant);
        Assert.Equal(0, saldoValor);
    }
}
