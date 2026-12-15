using RomaPro.Domain.Entities.Compras;

namespace RomaPro.UnitTests.Domain.Compras;

public class FacturaStateTests
{
    private static FacturaOC Nueva(decimal monto) => new()
    {
        Codigo = "FAC-0001",
        NumeroFactura = "A-001",
        MontoFacturado = monto,
        Estado = EstadoFacturaOC.Registrada
    };

    [Fact]
    public void Conciliar_DentroDeTolerancia_Conciliada()
    {
        // OC 1000, tolerancia 1% = ±10; facturado 1005 → conciliada
        var f = Nueva(1005m);
        f.Conciliar(1000m, 1000m, 10m, "admin", DateTime.UtcNow);
        Assert.Equal(EstadoFacturaOC.Conciliada, f.Estado);
        Assert.Equal(5m, f.Diferencia);
        Assert.Equal(1000m, f.MontoOC);
    }

    [Fact]
    public void Conciliar_FueraDeTolerancia_EnDiscrepancia()
    {
        // OC 1000, facturado 1050 → diferencia 50 > 10 → discrepancia
        var f = Nueva(1050m);
        f.Conciliar(1000m, 1000m, 10m, "admin", DateTime.UtcNow);
        Assert.Equal(EstadoFacturaOC.EnDiscrepancia, f.Estado);
        Assert.Equal(50m, f.Diferencia);
    }

    [Fact]
    public void Conciliar_DiferenciaNegativa_TambienAplica()
    {
        // Facturado 950 (−50) contra OC 1000 → discrepancia
        var f = Nueva(950m);
        f.Conciliar(1000m, 1000m, 10m, "admin", DateTime.UtcNow);
        Assert.Equal(EstadoFacturaOC.EnDiscrepancia, f.Estado);
        Assert.Equal(-50m, f.Diferencia);
    }

    [Fact]
    public void Conciliar_SoloDesdeRegistrada()
    {
        var f = Nueva(1000m);
        f.Conciliar(1000m, 1000m, 10m, "x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => f.Conciliar(1000m, 1000m, 10m, "x", DateTime.UtcNow));
    }

    [Fact]
    public void AceptarDiscrepancia_ExigeComentario()
    {
        var f = Nueva(1050m);
        f.Conciliar(1000m, 1000m, 10m, "x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => f.AceptarDiscrepancia("  ", "x", DateTime.UtcNow));
        f.AceptarDiscrepancia("Cargo de flete no presupuestado, autorizado por gerencia", "x", DateTime.UtcNow);
        Assert.Equal(EstadoFacturaOC.Conciliada, f.Estado);
        Assert.NotNull(f.ComentarioConciliacion);
    }

    [Fact]
    public void AceptarDiscrepancia_SoloDesdeDiscrepancia()
    {
        var f = Nueva(1005m);
        f.Conciliar(1000m, 1000m, 10m, "x", DateTime.UtcNow); // conciliada directa
        Assert.Throws<InvalidOperationException>(() => f.AceptarDiscrepancia("ok", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Anular_ExigeMotivo()
    {
        var f = Nueva(1000m);
        Assert.Throws<InvalidOperationException>(() => f.Anular("  ", "x", DateTime.UtcNow));
        f.Anular("factura duplicada", "x", DateTime.UtcNow);
        Assert.Equal(EstadoFacturaOC.Anulada, f.Estado);
        Assert.False(f.EsViva());
    }
}
