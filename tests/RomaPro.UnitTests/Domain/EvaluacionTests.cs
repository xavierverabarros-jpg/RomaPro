using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.UnitTests.Domain;

public class EvaluacionTests
{
    [Fact]
    public void Promedio_80_90_70_Es80()
    {
        var e = new EvaluacionProveedor { Cumplimiento = 80, Calidad = 90, Plazos = 70 };
        Assert.Equal(80.0m, e.Promedio);
    }

    [Fact]
    public void Validar_FueraDeRango_Falla()
    {
        var e = new EvaluacionProveedor { Anio = 2026, Mes = 3, Cumplimiento = 101, Calidad = 50, Plazos = 50 };
        Assert.Throws<InvalidOperationException>(() => e.Validar());
    }

    [Fact]
    public void Validar_Mes13_Falla()
    {
        var e = new EvaluacionProveedor { Anio = 2026, Mes = 13, Cumplimiento = 50, Calidad = 50, Plazos = 50 };
        Assert.Throws<InvalidOperationException>(() => e.Validar());
    }

    [Fact]
    public void Validar_DentroDeRango_Pasa()
    {
        var e = new EvaluacionProveedor { Anio = 2026, Mes = 3, Cumplimiento = 0, Calidad = 100, Plazos = 50 };
        e.Validar(); // no lanza
    }
}
