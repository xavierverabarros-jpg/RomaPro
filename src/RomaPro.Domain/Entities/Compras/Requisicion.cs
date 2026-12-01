using RomaPro.Domain.Common;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Domain.Entities.Compras;

public enum EstadoRequisicion
{
    Borrador = 0,
    Pendiente = 1,
    AprobadaPorNivel1 = 2,
    AprobadaPorNivel2 = 3,
    Aprobada = 4,
    Rechazada = 5,
    Cancelada = 6
}

/// <summary>
/// Requisición de compra con aprobación multinivel por montos (config en ConfiguracionCompras).
/// Niveles: 1=Jefatura, 2=Gerencia, 3=Administrador.
/// </summary>
public class Requisicion : EntityBase
{
    public string Codigo { get; set; } = string.Empty;              // "REQ-0001", único absoluto
    public int AreaId { get; set; }                                  // área del solicitante (server-side)
    public Area Area { get; set; } = null!;
    public Guid? AsociadoId { get; set; }                            // proveedor sugerido (opcional)
    public Asociado? Asociado { get; set; }
    public string SolicitantePor { get; set; } = string.Empty;       // nombre del empleado
    public string SolicitanteUsuarioId { get; set; } = string.Empty; // IDOR: dueño real
    public DateTime FechaRequerida { get; set; }
    public string Justificacion { get; set; } = string.Empty;        // min 20, max 1000
    public decimal MontoTotal { get; private set; }
    public EstadoRequisicion Estado { get; set; } = EstadoRequisicion.Borrador;

    public string? NombreArchivo { get; set; }
    public string? RutaAlmacenada { get; set; }
    public long TamanoBytes { get; set; }

    public int NivelActual { get; set; } = 1;                       // el flujo siempre inicia en 1
    /// <summary>Nivel final requerido por el monto (1..3); al aprobarse este nivel se convierte en Aprobada.</summary>
    public int NivelFinal { get; set; } = 1;
    public string? AprobadaPorNivel1Por { get; set; }
    public DateTime? AprobadaPorNivel1Fecha { get; set; }
    public string? AprobadaPorNivel2Por { get; set; }
    public DateTime? AprobadaPorNivel2Fecha { get; set; }
    public string? AprobadaPorNivel3Por { get; set; }
    public DateTime? AprobadaPorNivel3Fecha { get; set; }
    public int? RechazadaEnNivel { get; set; }
    public string? MotivoRechazo { get; set; }

    public ICollection<RequisicionItem> Items { get; set; } = new List<RequisicionItem>();

    /// <summary>Suma de líneas; invocar tras crear/editar ítems.</summary>
    public void RecalcularMonto()
    {
        if (Items.Count == 0)
            throw new InvalidOperationException("La requisición debe tener al menos un ítem.");
        MontoTotal = Math.Round(Items.Sum(i => i.Cantidad * i.PrecioUnitarioEstimado), 2);
    }

    public bool EsEditable() => Estado == EstadoRequisicion.Borrador;

    /// <summary>Borrador → Pendiente. El flujo SIEMPRE inicia en nivel 1 (Jefatura)
    /// y avanza nivel a nivel hasta NivelFinal (según el monto).</summary>
    public void Enviar(int nivelFinal)
    {
        if (Estado != EstadoRequisicion.Borrador)
            throw new InvalidOperationException("Solo una requisición en Borrador puede enviarse.");
        if (nivelFinal is < 1 or > 3)
            throw new InvalidOperationException("Nivel final inválido.");
        if (Items.Count == 0)
            throw new InvalidOperationException("La requisición debe tener al menos un ítem.");
        Estado = EstadoRequisicion.Pendiente;
        NivelActual = 1;
        NivelFinal = nivelFinal;
    }

    /// <summary>
    /// Aprobación del nivel actual (NivelActual). &lt;3 → AprobadaPorNivel{n} y avanza; =3 → Aprobada (terminal).
    /// El nivel esperado SIEMPRE se deriva de NivelActual (fijado por Enviar o por el avance de niveles).
    /// </summary>
    public void AprobarNivel(int nivel, string usuario, DateTime cuando)
    {
        if (Estado is not (EstadoRequisicion.Pendiente
            or EstadoRequisicion.AprobadaPorNivel1
            or EstadoRequisicion.AprobadaPorNivel2))
            throw new InvalidOperationException($"No se puede aprobar una requisición en estado {Estado}.");
        if (nivel != NivelActual)
            throw new InvalidOperationException($"Se esperaba la aprobación del nivel {NivelActual}, no del nivel {nivel}.");

        // ¿Es el nivel final requerido por el monto? → Aprobada; si no, avanza.
        var esNivelFinal = nivel >= NivelFinal;
        switch (nivel)
        {
            case 1:
                Estado = esNivelFinal ? EstadoRequisicion.Aprobada : EstadoRequisicion.AprobadaPorNivel1;
                AprobadaPorNivel1Por = usuario;
                AprobadaPorNivel1Fecha = cuando;
                if (!esNivelFinal) NivelActual = 2;
                break;
            case 2:
                Estado = esNivelFinal ? EstadoRequisicion.Aprobada : EstadoRequisicion.AprobadaPorNivel2;
                AprobadaPorNivel2Por = usuario;
                AprobadaPorNivel2Fecha = cuando;
                if (!esNivelFinal) NivelActual = 3;
                break;
            case 3:
                Estado = EstadoRequisicion.Aprobada;
                AprobadaPorNivel3Por = usuario;
                AprobadaPorNivel3Fecha = cuando;
                break;
        }
    }

    public void Rechazar(int nivel, string motivo, DateTime cuando)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new InvalidOperationException("El motivo del rechazo es obligatorio.");
        if (Estado is not (EstadoRequisicion.Pendiente
            or EstadoRequisicion.AprobadaPorNivel1
            or EstadoRequisicion.AprobadaPorNivel2))
            throw new InvalidOperationException($"No se puede rechazar una requisición en estado {Estado}.");

        Estado = EstadoRequisicion.Rechazada;
        RechazadaEnNivel = nivel;
        MotivoRechazo = motivo.Trim();
    }

    public void Cancelar(DateTime cuando)
    {
        if (Estado is not (EstadoRequisicion.Borrador or EstadoRequisicion.Pendiente))
            throw new InvalidOperationException($"Solo una requisición en Borrador o Pendiente puede cancelarse (la actual es {Estado}).");
        Estado = EstadoRequisicion.Cancelada;
    }
}
