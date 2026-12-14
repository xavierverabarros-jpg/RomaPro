using RomaPro.Domain.Entities.Compras;

namespace RomaPro.UnitTests.Domain.Compras;

public class CotizacionStateTests
{
    private static Cotizacion Nueva() => new()
    {
        Estado = EstadoCotizacion.Solicitada
    };

    private static CotizacionDetalle Detalle(decimal cantidad) => new()
    {
        Cantidad = cantidad
    };

    [Fact]
    public void RegistrarRespuesta_SoloDesdeSolicitada()
    {
        var c = Nueva();
        c.RegistrarRespuesta(5, null, null, DateTime.UtcNow);
        Assert.Equal(EstadoCotizacion.Recibida, c.Estado);
        Assert.NotNull(c.FechaRespuesta);
        Assert.Throws<InvalidOperationException>(() => c.RegistrarRespuesta(5, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void RegistrarRespuesta_PlazoNegativo_Lanza()
    {
        var c = Nueva();
        Assert.Throws<InvalidOperationException>(() => c.RegistrarRespuesta(-1, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void RecalcularCosto_SumaCantidadPorPrecio()
    {
        var c = Nueva();
        var d1 = Detalle(10m);
        var d2 = Detalle(2m);
        c.Detalles.Add(d1);
        c.Detalles.Add(d2);
        d1.PrecioCotizado = 3.5m;
        d2.PrecioCotizado = 50m;
        c.RecalcularCosto();
        // 10×3.5 = 35 + 2×50 = 100 → 135
        Assert.Equal(135m, c.CostoTotal);
    }

    [Fact]
    public void RecalcularCosto_SinPrecios_Null()
    {
        var c = Nueva();
        c.Detalles.Add(Detalle(10m));
        c.RecalcularCosto();
        Assert.Null(c.CostoTotal);
    }

    [Fact]
    public void Adjudicar_ExigeRecibidaConPrecios()
    {
        var c = Nueva();
        Assert.Throws<InvalidOperationException>(() => c.Adjudicar("x", DateTime.UtcNow));
        c.RegistrarRespuesta(5, null, null, DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => c.Adjudicar("x", DateTime.UtcNow)); // sin precios
        c.Detalles.Add(new CotizacionDetalle { Cantidad = 1m, PrecioCotizado = 10m });
        c.Adjudicar("x", DateTime.UtcNow);
        Assert.True(c.Adjudicada);
        Assert.Equal("x", c.AdjudicadaPor);
    }

    [Fact]
    public void Descartar_ExigePrecioRecibido()
    {
        var c = Nueva();
        Assert.Throws<InvalidOperationException>(() => c.Descartar());
        c.RegistrarRespuesta(5, null, null, DateTime.UtcNow);
        c.Detalles.Add(new CotizacionDetalle { Cantidad = 1m, PrecioCotizado = 10m });
        c.Descartar();
        Assert.Equal(EstadoCotizacion.Descartada, c.Estado);
    }

    [Fact]
    public void Descartar_Adjudicada_Lanza()
    {
        var c = Nueva();
        c.RegistrarRespuesta(5, null, null, DateTime.UtcNow);
        c.Detalles.Add(new CotizacionDetalle { Cantidad = 1m, PrecioCotizado = 10m });
        c.Adjudicar("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => c.Descartar());
    }
}
