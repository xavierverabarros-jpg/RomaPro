using RomaPro.Application.Common;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Interfaces;

/// <summary>
/// Cotizaciones por requisición: solicitar a N proveedores, registrar respuestas,
/// comparativo y adjudicación. La adjudicación no cambia el estado de la requisición
/// (sigue Aprobada); la OC ganadora se emite indicando el proveedor adjudicado.
/// </summary>
public interface ICotizacionService
{
    /// <summary>Cotizaciones de una requisición + sus datos para el comparativo.</summary>
    Task<IReadOnlyList<CotizacionDto>> PorRequisicionAsync(Guid requisicionId);
    /// <summary>Requisiciones Aprobadas con su estado de cotización (para la bandeja de trabajo).</summary>
    Task<PagedResult<RequisicionDto>> RequisicionesAprobadasAsync(int pagina, int tamanoPagina);

    Task<Result<CotizacionDto>> SolicitarAsync(CotizacionSolicitarInput input, string usuarioId);
    Task<Result<CotizacionDto>> RegistrarRespuestaAsync(Guid cotizacionId, CotizacionRespuestaInput input, string usuarioId);
    Task<Result> DescartarAsync(Guid cotizacionId, string usuarioId);
    /// <summary>Adjudica la cotización y desmarca las otras de la misma requisición.</summary>
    Task<Result> AdjudicarAsync(Guid cotizacionId, string usuarioId);
    /// <summary>Comparativo: cotizaciones recibidas de la requisición ordenadas por costo total.</summary>
    Task<IReadOnlyList<ComparativoFilaDto>> ComparativoAsync(Guid requisicionId);
    Task<Result> AnularAsync(Guid cotizacionId, string usuarioId);
}

public interface ICotizacionRepository
{
    Task<Cotizacion?> ObtenerConDetallesAsync(Guid id);
    Task<IReadOnlyList<Cotizacion>> PorRequisicionAsync(Guid requisicionId);
    /// <summary>¿Ya existe una cotización viva para este proveedor en esta requisición?</summary>
    Task<bool> ExisteVivaAsync(Guid requisicionId, Guid asociadoId, Guid? excluyendoId = null);
    Task AgregarAsync(Cotizacion cotizacion);
}
