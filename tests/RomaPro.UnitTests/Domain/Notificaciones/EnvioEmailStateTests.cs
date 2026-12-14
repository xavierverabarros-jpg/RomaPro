using RomaPro.Domain.Entities.Notificaciones;

namespace RomaPro.UnitTests.Domain.Notificaciones;

public class EnvioEmailStateTests
{
    private static EnvioEmail Nuevo() => new()
    {
        DestinatarioEmail = "usuario@romapro.local",
        Asunto = "Prueba",
        Cuerpo = "<p>Hola</p>",
        Estado = EstadoEnvioEmail.EnColado
    };

    [Fact]
    public void DebeIntentar_EnColado_YaVencidoElPlazo()
    {
        var e = Nuevo();
        var ahora = DateTime.UtcNow;
        e.ProximoIntento = ahora.AddMinutes(-1);
        Assert.True(e.DebeIntentar(ahora));
    }

    [Fact]
    public void DebeIntentar_NoTocaAun()
    {
        var e = Nuevo();
        var ahora = DateTime.UtcNow;
        e.ProximoIntento = ahora.AddMinutes(5);
        Assert.False(e.DebeIntentar(ahora));
    }

    [Fact]
    public void RegistrarEnvio_MarcaEstadoYFecha()
    {
        var e = Nuevo();
        var cuando = DateTime.UtcNow;
        e.RegistrarEnvio(cuando);
        Assert.Equal(EstadoEnvioEmail.Enviado, e.Estado);
        Assert.Equal(cuando, e.EnviadoFecha);
        Assert.Null(e.UltimoError);
    }

    [Fact]
    public void RegistrarFallo_BackoffExponencial()
    {
        var e = Nuevo();
        var ahora = DateTime.UtcNow;
        e.RegistrarFallo("timeout", ahora);
        Assert.Equal(1, e.Intentos);
        Assert.Equal(EstadoEnvioEmail.EnColado, e.Estado);
        Assert.Equal(ahora.AddMinutes(1), e.ProximoIntento);

        e.RegistrarFallo("timeout", ahora);
        Assert.Equal(2, e.Intentos);
        Assert.Equal(ahora.AddMinutes(2), e.ProximoIntento);

        e.RegistrarFallo("timeout", ahora);
        Assert.Equal(ahora.AddMinutes(4), e.ProximoIntento);
    }

    [Fact]
    public void RegistrarFallo_AbandonaTras5Intentos()
    {
        var e = Nuevo();
        var ahora = DateTime.UtcNow;
        for (var i = 0; i < EnvioEmail.MaxIntentos; i++)
            e.RegistrarFallo("timeout", ahora);
        Assert.Equal(EnvioEmail.MaxIntentos, e.Intentos);
        Assert.Equal(EstadoEnvioEmail.Abandonado, e.Estado);
    }

    [Fact]
    public void RegistrarFallo_TruncarErrorA1000()
    {
        var e = Nuevo();
        e.RegistrarFallo(new string('x', 5000), DateTime.UtcNow);
        Assert.Equal(1000, e.UltimoError!.Length);
    }
}
