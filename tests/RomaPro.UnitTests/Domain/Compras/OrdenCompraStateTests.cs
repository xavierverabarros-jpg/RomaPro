using RomaPro.Domain.Entities.Compras;

namespace RomaPro.UnitTests.Domain.Compras;

public class OrdenCompraStateTests
{
    private static OrdenDeCompra Nueva() => new()
    {
        Codigo = "OC-0001",
        FechaOrden = new DateTime(2026, 12, 1),
        MontoTotal = 500m,
        Estado = EstadoOrdenCompra.Emitida
    };

    [Fact]
    public void CicloCompleto_Emitida_Enviada_Recibida()
    {
        var o = Nueva();
        o.Enviar("compras@x", DateTime.UtcNow);
        Assert.Equal(EstadoOrdenCompra.Enviada, o.Estado);
        o.MarcarRecibida(parcial: false, "almacen@x", DateTime.UtcNow);
        Assert.Equal(EstadoOrdenCompra.Recibida, o.Estado);
        // Terminal
        Assert.Throws<InvalidOperationException>(() => o.Anular("motivo", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Emitida_RecibidaDirecto_Lanza()
    {
        var o = Nueva();
        Assert.Throws<InvalidOperationException>(() => o.MarcarRecibida(false, "x", DateTime.UtcNow));
    }

    [Fact]
    public void RecibidaParcial_A_Recibida_Ok_Reciproco_Lanza()
    {
        var o = Nueva();
        o.Enviar("x", DateTime.UtcNow);
        o.MarcarRecibida(true, "x", DateTime.UtcNow);
        Assert.Equal(EstadoOrdenCompra.RecibidaParcial, o.Estado);
        o.MarcarRecibida(false, "x", DateTime.UtcNow);
        Assert.Equal(EstadoOrdenCompra.Recibida, o.Estado);

        var o2 = Nueva();
        o2.Enviar("x", DateTime.UtcNow);
        o2.MarcarRecibida(false, "x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o2.MarcarRecibida(true, "x", DateTime.UtcNow));
    }

    [Fact]
    public void Anular_SinMotivo_Lanza()
    {
        var o = Nueva();
        Assert.Throws<InvalidOperationException>(() => o.Anular("  ", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Anular_DesdeEnviada_Y_DesdeRecibida_Lanza()
    {
        var o = Nueva();
        o.Anular("cambio de proveedor", "x", DateTime.UtcNow);
        Assert.Equal(EstadoOrdenCompra.Anulada, o.Estado);
        Assert.Throws<InvalidOperationException>(() => o.Enviar("x", DateTime.UtcNow)); // Anulada terminal

        var o2 = Nueva();
        o2.Enviar("x", DateTime.UtcNow);
        o2.MarcarRecibida(false, "x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o2.Anular("motivo", "x", DateTime.UtcNow));
    }
}
