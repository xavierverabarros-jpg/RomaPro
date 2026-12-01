using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.UnitTests.Domain.TalentoHumano;

public class EmpleadoEstadoTests
{
    private static Empleado Nuevo() => new()
    {
        Codigo = "EMP-9999", UsuarioId = "u1",
        Nombres = "Test", Apellidos = "Empleado",
        DocumentoIdentidad = "X-1",
        Estado = EstadoEmpleado.Activo
    };

    [Fact]
    public void Activo_PuedeIrAInactivoYRetirado()
    {
        var e = Nuevo();
        e.CambiarEstado(EstadoEmpleado.Inactivo);
        e.CambiarEstado(EstadoEmpleado.Activo);
        e.CambiarEstado(EstadoEmpleado.Retirado);
        Assert.Equal(EstadoEmpleado.Retirado, e.Estado);
    }

    [Fact]
    public void Retirado_EsTerminal()
    {
        var e = Nuevo();
        e.CambiarEstado(EstadoEmpleado.Retirado);
        Assert.Throws<InvalidOperationException>(() => e.CambiarEstado(EstadoEmpleado.Activo));
    }

    [Fact]
    public void Inactivo_NO_PuedeRetirarse()
    {
        var e = Nuevo();
        e.CambiarEstado(EstadoEmpleado.Inactivo);
        Assert.Throws<InvalidOperationException>(() => e.CambiarEstado(EstadoEmpleado.Retirado));
    }

    [Fact]
    public void AniosServicio_CuentaCompletos()
    {
        var e = Nuevo();
        e.FechaIngreso = new DateTime(2023, 6, 15);
        Assert.Equal(3, e.AniosServicio(new DateTime(2026, 12, 1)));
        Assert.Equal(2, e.AniosServicio(new DateTime(2026, 3, 1))); // aún no cumple el 3er año
    }
}

public class ContratoTests
{
    private static Contrato Nuevo(DateTime? fin) => new()
    {
        FechaInicio = new DateTime(2026, 1, 1),
        FechaFin = fin,
        Estado = EstadoContrato.Vigente
    };

    [Fact]
    public void PorVencer_En29Dias_ConVentana30()
    {
        var hoy = new DateTime(2026, 12, 1);
        var c = Nuevo(hoy.AddDays(29));
        Assert.True(c.PorVencer(hoy, 30));
        Assert.False(c.EstaVencido(hoy));
    }

    [Fact]
    public void Vencido_Ayer()
    {
        var hoy = new DateTime(2026, 12, 1);
        var c = Nuevo(hoy.AddDays(-1));
        Assert.True(c.EstaVencido(hoy));
        Assert.False(c.PorVencer(hoy, 30));
    }

    [Fact]
    public void MarcarVencido_TransicionaDesdeVigente()
    {
        var hoy = new DateTime(2026, 12, 1);
        var c = Nuevo(hoy.AddDays(-10));
        c.MarcarVencido(hoy);
        Assert.Equal(EstadoContrato.Vencido, c.Estado);
    }

    [Fact]
    public void Finalizar_SoloDesdeVigente()
    {
        var c = Nuevo(null);
        c.Finalizar();
        Assert.Equal(EstadoContrato.Finalizado, c.Estado);
        Assert.Throws<InvalidOperationException>(() => c.Anular());
    }

    [Fact]
    public void Indefinido_SinFin_NuncaVence()
    {
        var c = Nuevo(null);
        Assert.False(c.EstaVencido(DateTime.MaxValue));
    }
}
