using RomaPro.Application.Common;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Interfaces;

/// <summary>
/// Recepciones detalladas de OC: recibir por ítem (parciales), acumulados y estado.
/// Cada recepción genera ingresos a Inventarios por ítem con ArticuloId vía
/// IInventarioIntegracionService (idempotente por RecepcionOCId). Al acumular el
/// total pedido, la OC pasa a Recibida (termina el flujo clásico).
/// </summary>
public interface IRecepcionService
{
    /// <summary>Recepciones de una OC.</summary>
    Task<IReadOnlyList<RecepcionOCDto>> PorOrdenAsync(Guid ordenCompraId);
    /// <summary>Ítems de la OC con acumulados y pendientes (pantalla de recepción).</summary>
    Task<Result<IReadOnlyList<ItemPendienteDto>>> PendientesAsync(Guid ordenCompraId);
    /// <summary>Registrar una recepción (valida tope por acumulado y genera ingresos).</summary>
    Task<Result<RecepcionOCDto>> RegistrarAsync(RecepcionRegistrarInput input, string usuarioId);
}

public interface IRecepcionRepository
{
    Task<RecepcionOC?> ObtenerConDetallesAsync(Guid id);
    Task<IReadOnlyList<RecepcionOC>> PorOrdenAsync(Guid ordenCompraId);
    Task<string> SiguienteCodigoAsync();
    Task AgregarAsync(RecepcionOC recepcion);
}
