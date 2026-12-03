using RomaPro.Domain.Entities.Mantenimiento;

namespace RomaPro.UnitTests.Domain.Mantenimiento;

public class ActivoStateTests
{
    private static Activo Nuevo() => new()
    {
        Codigo = "ACT-0001",
        Nombre = "Bomba principal",
        UbicacionFisica = "Planta 1"
    };

    [Fact]
    public void Operativo_EnMantenimiento_Operativo()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoActivo.EnMantenimiento);
        Assert.Equal(EstadoActivo.EnMantenimiento, a.Estado);
        a.CambiarEstado(EstadoActivo.Operativo);
        Assert.Equal(EstadoActivo.Operativo, a.Estado);
    }

    [Fact]
    public void Operativo_FueraDeServicio_Operativo()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoActivo.FueraDeServicio);
        a.CambiarEstado(EstadoActivo.Operativo);
        Assert.Equal(EstadoActivo.Operativo, a.Estado);
    }

    [Fact]
    public void EnMantenimiento_FueraDeServicio_Operativo()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoActivo.EnMantenimiento);
        a.CambiarEstado(EstadoActivo.FueraDeServicio);
        a.CambiarEstado(EstadoActivo.Operativo);
        Assert.Equal(EstadoActivo.Operativo, a.Estado);
    }

    [Fact]
    public void Baja_DesdeCualquierEstado_Terminal()
    {
        foreach (var inicial in new[] { EstadoActivo.Operativo, EstadoActivo.EnMantenimiento, EstadoActivo.FueraDeServicio })
        {
            var a = Nuevo();
            a.Estado = inicial;
            a.CambiarEstado(EstadoActivo.Baja);
            Assert.Throws<InvalidOperationException>(() => a.CambiarEstado(EstadoActivo.Operativo));
        }
    }

    [Fact]
    public void FueraDeServicio_EnMantenimiento_Lanza()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoActivo.FueraDeServicio);
        Assert.Throws<InvalidOperationException>(() => a.CambiarEstado(EstadoActivo.EnMantenimiento));
    }
}
