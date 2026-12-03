using RomaPro.Domain.Entities.Mantenimiento;

namespace RomaPro.UnitTests.Domain.Mantenimiento;

public class OrdenTrabajoStateTests
{
    private static OrdenDeTrabajo Nueva() => new()
    {
        Codigo = "OT-0001",
        Titulo = "Cambio de aceite",
        Estado = EstadoOrdenTrabajo.Abierta
    };

    [Fact]
    public void Abierta_Iniciar_EnProceso()
    {
        var o = Nueva();
        o.Iniciar("tecnico@x", DateTime.UtcNow);
        Assert.Equal(EstadoOrdenTrabajo.EnProceso, o.Estado);
        Assert.Equal("tecnico@x", o.IniciadaPor);
        Assert.NotNull(o.IniciadaFecha);
    }

    [Fact]
    public void Completar_SoloDesdeEnProceso()
    {
        var o = Nueva();
        Assert.Throws<InvalidOperationException>(() => o.Completar(2m, 0m, 0m, "x", DateTime.UtcNow));
    }

    [Fact]
    public void Completar_HorasCero_Lanza()
    {
        var o = Nueva();
        o.Iniciar("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.Completar(0m, 0m, 0m, "x", DateTime.UtcNow));
    }

    [Fact]
    public void Completar_CostoNegativo_Lanza()
    {
        var o = Nueva();
        o.Iniciar("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.Completar(2m, -10m, 0m, "x", DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => o.Completar(2m, 0m, -10m, "x", DateTime.UtcNow));
    }

    [Fact]
    public void Cancelar_ExigeMotivo()
    {
        var o = Nueva();
        Assert.Throws<InvalidOperationException>(() => o.Cancelar("  ", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Cancelar_DesdeCompletada_Lanza()
    {
        var o = Nueva();
        o.Iniciar("x", DateTime.UtcNow);
        o.Completar(2m, 0m, 0m, "x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.Cancelar("motivo", "x", DateTime.UtcNow));
    }

    [Fact]
    public void AceptaRepuestos_SoloVivas()
    {
        var o = Nueva();
        Assert.True(o.AceptaRepuestos()); // Abierta
        o.Iniciar("x", DateTime.UtcNow);
        Assert.True(o.AceptaRepuestos()); // EnProceso
        o.Completar(2m, 0m, 0m, "x", DateTime.UtcNow);
        Assert.False(o.AceptaRepuestos()); // Completada
    }
}

public class PlanPreventivoTests
{
    private static PlanPreventivo Nuevo(FrecuenciaPlan tipo, int valor) => new()
    {
        Nombre = "Plan",
        FrecuenciaTipo = tipo,
        FrecuenciaValor = valor,
        ProximaGeneracion = new DateTime(2027, 1, 10)
    };

    [Fact]
    public void CalcularProxima_Dias()
    {
        var p = Nuevo(FrecuenciaPlan.Dias, 7);
        Assert.Equal(new DateTime(2027, 1, 17), p.CalcularProxima(p.ProximaGeneracion));
    }

    [Fact]
    public void CalcularProxima_Semanas()
    {
        var p = Nuevo(FrecuenciaPlan.Semanas, 2);
        Assert.Equal(new DateTime(2027, 1, 24), p.CalcularProxima(p.ProximaGeneracion));
    }

    [Fact]
    public void CalcularProxima_Meses_CruzaMes()
    {
        var p = Nuevo(FrecuenciaPlan.Meses, 1);
        Assert.Equal(new DateTime(2027, 2, 10), p.CalcularProxima(p.ProximaGeneracion));
    }

    [Fact]
    public void CalcularProxima_Meses_FinDeMes()
    {
        var p = Nuevo(FrecuenciaPlan.Meses, 1);
        p.ProximaGeneracion = new DateTime(2027, 1, 31);
        Assert.Equal(new DateTime(2027, 2, 28), p.CalcularProxima(p.ProximaGeneracion));
    }
}
