using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.UnitTests.Domain.TalentoHumano;

/// <summary>Flujo de aprobación en 2 pasos: Borrador→Pendiente→AprobadaPorJefatura→Aprobada.</summary>
public class SolicitudAusenciaStateTests
{
    private static SolicitudAusencia Nueva() => new()
    {
        FechaInicio = new DateTime(2026, 12, 10),
        FechaFin = new DateTime(2026, 12, 14),
        Estado = EstadoSolicitudAusencia.Borrador
    };

    [Fact]
    public void FijarDias_CalculaInclusivo()
    {
        var s = Nueva();
        s.FijarDias();
        Assert.Equal(5, s.DiasCalendario);
    }

    [Fact]
    public void FijarDias_FechasInvertidas_Falla()
    {
        var s = Nueva();
        s.FechaFin = new DateTime(2026, 12, 1);
        Assert.Throws<InvalidOperationException>(() => s.FijarDias());
    }

    [Fact]
    public void Borrador_SeEnvia_APendiente()
    {
        var s = Nueva();
        s.Enviar();
        Assert.Equal(EstadoSolicitudAusencia.Pendiente, s.Estado);
    }

    [Fact]
    public void Pendiente_SeAprobaraPorJefatura()
    {
        var s = Nueva();
        s.Enviar();
        s.AprobarPorJefatura("jefe@x", DateTime.UtcNow);
        Assert.Equal(EstadoSolicitudAusencia.AprobadaPorJefatura, s.Estado);
        Assert.Equal("jefe@x", s.AprobadaPorJefaturaPor);
    }

    [Fact]
    public void AprobadaPorJefatura_SeAprobaraPorRrhh_Terminal()
    {
        var s = Nueva();
        s.Enviar();
        s.AprobarPorJefatura("jefe@x", DateTime.UtcNow);
        s.AprobarPorRrhh("rrhh@x", DateTime.UtcNow);
        Assert.Equal(EstadoSolicitudAusencia.Aprobada, s.Estado);
        Assert.Throws<InvalidOperationException>(() => s.Cancelar(DateTime.UtcNow));
    }

    [Fact]
    public void Borrador_NO_PuedeAprobarse_Directo()
    {
        var s = Nueva();
        Assert.Throws<InvalidOperationException>(() => s.AprobarPorJefatura("jefe@x", DateTime.UtcNow));
    }

    [Fact]
    public void Pendiente_NO_PuedeSaltarA_Rrhh()
    {
        var s = Nueva();
        s.Enviar();
        Assert.Throws<InvalidOperationException>(() => s.AprobarPorRrhh("rrhh@x", DateTime.UtcNow));
    }

    [Fact]
    public void Rechazar_SinMotivo_Falla()
    {
        var s = Nueva();
        s.Enviar();
        Assert.Throws<InvalidOperationException>(() => s.Rechazar("jefe@x", "  ", DateTime.UtcNow));
    }

    [Fact]
    public void Pendiente_PuedeRechazarse_ConMotivo()
    {
        var s = Nueva();
        s.Enviar();
        s.Rechazar("jefe@x", "Semana crítica", DateTime.UtcNow);
        Assert.Equal(EstadoSolicitudAusencia.Rechazada, s.Estado);
        Assert.Equal("Semana crítica", s.MotivoRechazo);
    }

    [Fact]
    public void Pendiente_PuedeCancelarse_PeroNoAprobadaPorJefatura()
    {
        var s = Nueva();
        s.Enviar();
        s.Cancelar(DateTime.UtcNow);
        Assert.Equal(EstadoSolicitudAusencia.Cancelada, s.Estado);

        var s2 = Nueva();
        s2.Enviar();
        s2.AprobarPorJefatura("jefe@x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => s2.Cancelar(DateTime.UtcNow));
    }

    [Fact]
    public void Rechazada_EsTerminal()
    {
        var s = Nueva();
        s.Enviar();
        s.Rechazar("jefe@x", "motivo", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => s.Enviar());
        Assert.Throws<InvalidOperationException>(() => s.AprobarPorJefatura("jefe@x", DateTime.UtcNow));
    }
}
