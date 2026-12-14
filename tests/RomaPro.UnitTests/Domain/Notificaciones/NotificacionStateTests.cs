using RomaPro.Domain.Entities.Notificaciones;

namespace RomaPro.UnitTests.Domain.Notificaciones;

public class NotificacionStateTests
{
    [Fact]
    public void MarcarLeida_EstampaFecha()
    {
        var n = new Notificacion { Titulo = "Test", UsuarioDestinoId = "u1" };
        var cuando = DateTime.UtcNow;
        n.MarcarLeida(cuando);
        Assert.True(n.Leida);
        Assert.Equal(cuando, n.LeidaFecha);
    }

    [Fact]
    public void MarcarLeida_YaLeida_IgualFechaOriginal()
    {
        var n = new Notificacion { Titulo = "Test", UsuarioDestinoId = "u1" };
        var cuando = DateTime.UtcNow;
        n.MarcarLeida(cuando);
        var primera = n.LeidaFecha;
        n.MarcarLeida(cuando.AddDays(1));
        Assert.Equal(primera, n.LeidaFecha); // idempotente
    }

    [Fact]
    public void MarcarNoLeida_LimpiaFecha()
    {
        var n = new Notificacion { Titulo = "Test", UsuarioDestinoId = "u1" };
        n.MarcarLeida(DateTime.UtcNow);
        n.MarcarNoLeida();
        Assert.False(n.Leida);
        Assert.Null(n.LeidaFecha);
    }
}
