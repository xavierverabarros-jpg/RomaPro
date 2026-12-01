using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.UnitTests.Domain;

/// <summary>Reglas de la máquina de estados del ciclo de vida del asociado.</summary>
public class AsociadoStateTests
{
    private static Asociado Nuevo() => new()
    {
        Codigo = "ASO-9999",
        RazonSocial = "Test S.A.",
        IdentificacionFiscal = "X-1",
        Estado = EstadoAsociado.Potencial
    };

    [Fact]
    public void Potencial_PuedeIrAEnHomologacion()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoAsociado.EnHomologacion);
        Assert.Equal(EstadoAsociado.EnHomologacion, a.Estado);
    }

    [Fact]
    public void Potencial_PuedeIrAActivo_SinHomologacion()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoAsociado.Activo);
        Assert.Equal(EstadoAsociado.Activo, a.Estado);
    }

    [Fact]
    public void Potencial_NoPuedeSuspenderse()
    {
        var a = Nuevo();
        Assert.Throws<InvalidOperationException>(() => a.CambiarEstado(EstadoAsociado.Suspendido));
    }

    [Fact]
    public void Activo_PuedeSuspenderserYRetirarse()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoAsociado.Activo);
        a.CambiarEstado(EstadoAsociado.Suspendido);
        Assert.Equal(EstadoAsociado.Suspendido, a.Estado);
        a.Retirar();
        Assert.Equal(EstadoAsociado.Retirado, a.Estado);
    }

    [Fact]
    public void Retirado_EsTerminal()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoAsociado.Activo);
        a.Retirar();
        Assert.Throws<InvalidOperationException>(() => a.CambiarEstado(EstadoAsociado.Activo));
    }

    [Fact]
    public void Potencial_NoPuedeRetirarse_Directo()
    {
        var a = Nuevo();
        Assert.Throws<InvalidOperationException>(() => a.Retirar());
    }

    [Fact]
    public void Suspendido_PuedeReactivarse()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoAsociado.Activo);
        a.CambiarEstado(EstadoAsociado.Suspendido);
        a.CambiarEstado(EstadoAsociado.Activo);
        Assert.Equal(EstadoAsociado.Activo, a.Estado);
    }

    [Fact]
    public void CambioAlMismoEstado_Falla()
    {
        var a = Nuevo();
        Assert.Throws<InvalidOperationException>(() => a.CambiarEstado(EstadoAsociado.Potencial));
    }

    [Fact]
    public void EnHomologacion_PuedeVolverAPotencial_Desechar()
    {
        var a = Nuevo();
        a.CambiarEstado(EstadoAsociado.EnHomologacion);
        a.CambiarEstado(EstadoAsociado.Potencial);
        Assert.Equal(EstadoAsociado.Potencial, a.Estado);
    }
}
