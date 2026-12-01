using RomaPro.Domain.Entities.Compras;

namespace RomaPro.UnitTests.Domain.Compras;

/// <summary>Flujo multinivel por montos de la requisición.</summary>
public class RequisicionStateTests
{
    private static Requisicion Nueva() => new()
    {
        Codigo = "REQ-0001",
        Justificacion = "Se requiere material de oficina para el área comercial",
        FechaRequerida = new DateTime(2027, 1, 15)
    };

    private static void AgregarItem(Requisicion r, decimal cantidad, decimal precio)
    {
        r.Items.Add(new RequisicionItem { Descripcion = "Lápices", Cantidad = cantidad, PrecioUnitarioEstimado = precio });
        r.RecalcularMonto();
    }

    [Fact]
    public void FlujoCompleto_TresNiveles()
    {
        var r = Nueva();
        AgregarItem(r, 100, 100); // 10,000 > N2 → nivel final 3
        r.Enviar(3);
        Assert.Equal(EstadoRequisicion.Pendiente, r.Estado);
        Assert.Equal(1, r.NivelActual); // el flujo siempre inicia en nivel 1

        r.AprobarNivel(1, "jefatura@x", DateTime.UtcNow);
        Assert.Equal(EstadoRequisicion.AprobadaPorNivel1, r.Estado);
        r.AprobarNivel(2, "gerencia@x", DateTime.UtcNow);
        Assert.Equal(EstadoRequisicion.AprobadaPorNivel2, r.Estado);
        r.AprobarNivel(3, "admin@x", DateTime.UtcNow);
        Assert.Equal(EstadoRequisicion.Aprobada, r.Estado);
    }

    [Fact]
    public void Flujo_NivelFinal2_TerminaEnGerencia()
    {
        var r = Nueva();
        AgregarItem(r, 100, 25); // 2,500 → nivel final 2
        r.Enviar(2);
        Assert.Equal(1, r.NivelActual);
        r.AprobarNivel(1, "jefatura@x", DateTime.UtcNow);
        // Nivel 2 es el final → Aprobada directa
        r.AprobarNivel(2, "gerencia@x", DateTime.UtcNow);
        Assert.Equal(EstadoRequisicion.Aprobada, r.Estado);
    }

    [Fact]
    public void Flujo_NivelFinal1_SoloJefatura()
    {
        var r = Nueva();
        AgregarItem(r, 1, 500); // 500 → nivel final 1
        r.Enviar(1);
        r.AprobarNivel(1, "jefatura@x", DateTime.UtcNow);
        Assert.Equal(EstadoRequisicion.Aprobada, r.Estado);
    }

    [Fact]
    public void Aprobar_NivelIncorrecto_Lanza()
    {
        var r = Nueva();
        AgregarItem(r, 1, 500); // 500 → nivel 1
        r.Enviar(1);
        Assert.Throws<InvalidOperationException>(() => r.AprobarNivel(3, "admin@x", DateTime.UtcNow));
    }

    [Fact]
    public void Aprobar_FueraDeSecuencia_Lanza()
    {
        var r = Nueva();
        AgregarItem(r, 100, 100);
        r.Enviar(3);
        r.AprobarNivel(1, "jefatura@x", DateTime.UtcNow);
        // Ya está en nivel 2; aprobar nivel 1 de nuevo lanza
        Assert.Throws<InvalidOperationException>(() => r.AprobarNivel(1, "jefatura@x", DateTime.UtcNow));
    }

    [Fact]
    public void Rechazar_SinMotivo_Lanza()
    {
        var r = Nueva();
        AgregarItem(r, 1, 100);
        r.Enviar(1);
        Assert.Throws<InvalidOperationException>(() => r.Rechazar(1, "  ", DateTime.UtcNow));
    }

    [Fact]
    public void Rechazar_DesdeAprobada_Lanza()
    {
        var r = Nueva();
        AgregarItem(r, 100, 100); // 10,000 → nivel final 3
        r.Enviar(3);
        r.AprobarNivel(1, "j@x", DateTime.UtcNow);
        r.AprobarNivel(2, "g@x", DateTime.UtcNow);
        r.AprobarNivel(3, "a@x", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => r.Rechazar(1, "motivo", DateTime.UtcNow));
    }

    [Fact]
    public void Cancelar_SoloBorradorOPendiente()
    {
        var r = Nueva();
        AgregarItem(r, 1, 500);
        r.Cancelar(DateTime.UtcNow); // Borrador ok
        Assert.Equal(EstadoRequisicion.Cancelada, r.Estado);

        var r2 = Nueva();
        AgregarItem(r2, 1, 500);
        r2.Enviar(1);
        r2.Cancelar(DateTime.UtcNow); // Pendiente ok
        Assert.Equal(EstadoRequisicion.Cancelada, r2.Estado);
    }

    [Fact]
    public void RecalcularMonto_SumaYRedondeo()
    {
        var r = Nueva();
        r.Items.Add(new RequisicionItem { Descripcion = "A", Cantidad = 3, PrecioUnitarioEstimado = 33.335m });
        r.Items.Add(new RequisicionItem { Descripcion = "B", Cantidad = 2, PrecioUnitarioEstimado = 10m });
        r.RecalcularMonto();
        Assert.Equal(Math.Round(3 * 33.335m + 20m, 2), r.MontoTotal);
    }

    [Fact]
    public void RecalcularMonto_SinItems_Lanza()
    {
        var r = Nueva();
        Assert.Throws<InvalidOperationException>(() => r.RecalcularMonto());
    }

    [Fact]
    public void Enviar_SinItems_Lanza()
    {
        var r = Nueva();
        Assert.Throws<InvalidOperationException>(() => r.Enviar(1));
    }
}
