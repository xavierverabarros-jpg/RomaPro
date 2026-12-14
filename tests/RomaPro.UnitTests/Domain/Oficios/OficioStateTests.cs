using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.UnitTests.Domain.Oficios;

public class OficioStateTests
{
    private static Oficio Nuevo() => new()
    {
        Codigo = "OFI-2026-0001",
        Asunto = "Solicitud de certificación",
        Destinatario = "Ministerio de Comercio",
        Estado = EstadoOficio.Elaboracion
    };

    [Fact]
    public void FlujoCompleto_Elaboracion_Respondido()
    {
        var o = Nuevo();
        o.EnviarARevision("autor", DateTime.UtcNow);
        Assert.Equal(EstadoOficio.EnRevision, o.Estado);
        o.AprobarRevision("revisor", DateTime.UtcNow);
        Assert.Equal(EstadoOficio.PorFirmar, o.Estado);
        o.Firmar("firmante", DateTime.UtcNow);
        Assert.Equal(EstadoOficio.Emitido, o.Estado);
        Assert.NotNull(o.FirmadoPor);
        Assert.NotNull(o.EmitidoFecha);
        o.RegistrarRespuesta("Respuesta recibida por correo", DateTime.UtcNow);
        Assert.Equal(EstadoOficio.Respondido, o.Estado);
        Assert.NotNull(o.RespondidaFecha);
    }

    [Fact]
    public void EnviarARevision_SoloDesdeElaboracion()
    {
        var o = Nuevo();
        o.EnviarARevision("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.EnviarARevision("x", DateTime.UtcNow));
    }

    [Fact]
    public void Devolver_ExigeObservaciones()
    {
        var o = Nuevo();
        o.EnviarARevision("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.Devolver("r", DateTime.UtcNow, "  "));
    }

    [Fact]
    public void Devolver_DesdeElaboracion_Lanza()
    {
        var o = Nuevo();
        Assert.Throws<InvalidOperationException>(() => o.Devolver("r", DateTime.UtcNow, "obs"));
    }

    [Fact]
    public void Firmar_SoloDesdePorFirmar()
    {
        var o = Nuevo();
        Assert.Throws<InvalidOperationException>(() => o.Firmar("x", DateTime.UtcNow));
        o.EnviarARevision("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.Firmar("x", DateTime.UtcNow)); // aún EnRevision
    }

    [Fact]
    public void RegistrarRespuesta_ExigeResumen()
    {
        var o = Nuevo();
        o.EnviarARevision("x", DateTime.UtcNow);
        o.AprobarRevision("x", DateTime.UtcNow);
        o.Firmar("x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.RegistrarRespuesta("  ", DateTime.UtcNow));
    }

    [Fact]
    public void RegistrarRespuesta_SoloDesdeEmitido()
    {
        var o = Nuevo();
        Assert.Throws<InvalidOperationException>(() => o.RegistrarRespuesta("ok", DateTime.UtcNow));
    }

    [Fact]
    public void Anular_Respondido_Lanza()
    {
        var o = Nuevo();
        o.EnviarARevision("x", DateTime.UtcNow);
        o.AprobarRevision("x", DateTime.UtcNow);
        o.Firmar("x", DateTime.UtcNow);
        o.RegistrarRespuesta("ok", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => o.Anular("motivo", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Anular_ExigeMotivo()
    {
        var o = Nuevo();
        Assert.Throws<InvalidOperationException>(() => o.Anular("  ", "x", DateTime.UtcNow));
    }

    [Fact]
    public void Vencimientos_PlazoVencidoYPorVencer()
    {
        var o = Nuevo();
        o.EnviarARevision("x", DateTime.UtcNow);
        o.AprobarRevision("x", DateTime.UtcNow);
        o.Firmar("x", DateTime.UtcNow);
        var hoy = DateTime.Today;

        o.PlazoRespuesta = hoy.AddDays(-1);
        Assert.True(o.EstaVencido(hoy));
        Assert.False(o.PorVencer(hoy, 7));

        o.PlazoRespuesta = hoy.AddDays(5);
        Assert.False(o.EstaVencido(hoy));
        Assert.True(o.PorVencer(hoy, 7));
        Assert.False(o.PorVencer(hoy, 3));

        o.PlazoRespuesta = hoy.AddDays(30);
        Assert.False(o.PorVencer(hoy, 7));
    }

    [Fact]
    public void Vencimientos_NoAplicanFueraDeEmitido()
    {
        var o = Nuevo();
        o.PlazoRespuesta = DateTime.Today.AddDays(-10);
        // Estado Elaboracion: no cuenta como vencido
        Assert.False(o.EstaVencido(DateTime.Today));
        Assert.False(o.PorVencer(DateTime.Today, 7));
    }
}
