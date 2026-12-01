using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.UnitTests.Domain;

public class DocumentoVigenciaTests
{
    private static DocumentoAsociado ConVencimiento(DateTime? vence) => new()
    {
        NombreArchivo = "test.pdf",
        RutaAlmacenada = "x/1.pdf",
        FechaVencimiento = vence
    };

    [Fact]
    public void Vencido_Ayer_EstaVencido()
    {
        var d = ConVencimiento(DateTime.Today.AddDays(-1));
        Assert.True(d.EstaVencido(DateTime.Today));
    }

    [Fact]
    public void VenceHoy_NoEstaVencido_PeroPorVencer()
    {
        var d = ConVencimiento(DateTime.Today);
        Assert.False(d.EstaVencido(DateTime.Today));
        Assert.True(d.PorVencer(DateTime.Today, 30));
    }

    [Fact]
    public void VenceEn29Dias_PorVencerConVentana30()
    {
        var d = ConVencimiento(DateTime.Today.AddDays(29));
        Assert.True(d.PorVencer(DateTime.Today, 30));
    }

    [Fact]
    public void VenceEn31Dias_NoPorVencerConVentana30()
    {
        var d = ConVencimiento(DateTime.Today.AddDays(31));
        Assert.False(d.PorVencer(DateTime.Today, 30));
    }

    [Fact]
    public void SinVencimiento_NuncaVencido()
    {
        var d = ConVencimiento(null);
        Assert.False(d.EstaVencido(DateTime.Today));
        Assert.False(d.PorVencer(DateTime.Today, 30));
    }
}
