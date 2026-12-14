using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.UnitTests.Domain.Inventarios;

public class ConteoFisicoStateTests
{
    private static ConteoFisico Nuevo() => new()
    {
        Codigo = "CON-0001",
        Estado = EstadoConteoFisico.Abierto
    };

    private static ConteoFisicoLinea NuevaLinea(decimal sistema) => new()
    {
        CantidadSistema = sistema
    };

    [Fact]
    public void Contar_FijaCantidadYDiferencia()
    {
        var linea = NuevaLinea(10m);
        linea.Contar(8m, "faltante en estante A");
        Assert.Equal(8m, linea.CantidadFisica);
        Assert.Equal(-2m, linea.Diferencia);
        Assert.True(linea.GeneraAjuste());
    }

    [Fact]
    public void Contar_Negativo_Lanza()
    {
        var linea = NuevaLinea(10m);
        Assert.Throws<InvalidOperationException>(() => linea.Contar(-1m, null));
    }

    [Fact]
    public void Contar_SinDiferencia_NoGeneraAjuste()
    {
        var linea = NuevaLinea(10m);
        linea.Contar(10m, null);
        Assert.Equal(0m, linea.Diferencia);
        Assert.False(linea.GeneraAjuste()); // igual al sistema: sin ajuste
    }

    [Fact]
    public void SinContar_DiferenciaNull_NoGeneraAjuste()
    {
        var linea = NuevaLinea(10m);
        Assert.Null(linea.Diferencia);
        Assert.False(linea.GeneraAjuste());
    }

    [Fact]
    public void Cerrar_SoloAbierto()
    {
        var c = Nuevo();
        c.Lineas.Add(NuevaLinea(10m));
        c.Cerrar("usuario", DateTime.UtcNow);
        Assert.Equal(EstadoConteoFisico.Cerrado, c.Estado);
        Assert.Throws<InvalidOperationException>(() => c.Cerrar("x", DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => c.Anular("motivo", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Cerrar_SinLineasActivas_Lanza()
    {
        var c = Nuevo();
        var linea = NuevaLinea(10m);
        linea.Anulado = true;
        c.Lineas.Add(linea);
        Assert.Throws<InvalidOperationException>(() => c.Cerrar("x", DateTime.UtcNow));
    }

    [Fact]
    public void Cerrar_ConLineasSinContar_Permitido()
    {
        // Líneas sin contar no bloquean el cierre (no generan ajuste)
        var c = Nuevo();
        c.Lineas.Add(NuevaLinea(10m));
        c.Cerrar("x", DateTime.UtcNow);
        Assert.Equal(EstadoConteoFisico.Cerrado, c.Estado);
    }

    [Fact]
    public void Anular_ExigeMotivo_SoloAbierto()
    {
        var c = Nuevo();
        Assert.Throws<InvalidOperationException>(() => c.Anular("  ", "x", DateTime.UtcNow));
        c.Anular("conteo duplicado", "x", DateTime.UtcNow);
        Assert.Equal(EstadoConteoFisico.Anulado, c.Estado);
    }

    [Fact]
    public void NumeroSerie_SoloCantidad1()
    {
        Assert.Throws<InvalidOperationException>(() => MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Guid.NewGuid(), Guid.NewGuid(), null,
            5m, 10m, null, null, "user", DateTime.UtcNow,
            numeroSerie: "SN-001"));

        // Cantidad 1 con serie: OK
        var m = MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Guid.NewGuid(), Guid.NewGuid(), null,
            1m, 10m, null, null, "user", DateTime.UtcNow,
            numeroSerie: "SN-001");
        Assert.Equal("SN-001", m.NumeroSerie);
    }

    [Fact]
    public void Crear_ConLoteYVencimiento()
    {
        var vence = new DateTime(2027, 6, 30);
        var m = MovimientoInventario.Crear(
            TipoMovimientoInventario.Ingreso, Guid.NewGuid(), Guid.NewGuid(), null,
            100m, 5m, null, null, "user", DateTime.UtcNow,
            lote: "L-2026-014", fechaVencimiento: vence);
        Assert.Equal("L-2026-014", m.Lote);
        Assert.Equal(vence, m.FechaVencimiento);
        Assert.Null(m.NumeroSerie);
    }
}
