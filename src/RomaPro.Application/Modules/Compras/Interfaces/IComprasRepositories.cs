using RomaPro.Domain.Entities.Compras;
using RomaPro.Application.Modules.Compras.Dtos;

namespace RomaPro.Application.Modules.Compras.Interfaces;

public interface IRequisicionRepository
{
    Task<Requisicion?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<Requisicion> Items, int Total)> BuscarAsync(RequisicionFiltro filtro, int pagina, int tamanoPagina);
    /// <summary>Solo propias del usuario (IDOR-safe para autoservicio).</summary>
    Task<(IReadOnlyList<Requisicion> Items, int Total)> BuscarPorSolicitanteAsync(string usuarioId, int pagina, int tamanoPagina);
    /// <summary>Cola del nivel: Pendiente con NivelActual==nivel, o AprobadaPorNivel{n-1} con NivelActual==nivel.</summary>
    Task<IReadOnlyList<Requisicion>> PendientesDeNivelAsync(int nivel);
    Task<IReadOnlyList<Requisicion>> AprobadasSinOrdenAsync();
    Task<bool> TieneOrdenVivaAsync(Guid requisicionId);
    Task<string> SiguienteCodigoAsync();
}

public interface IOrdenDeCompraRepository
{
    Task<OrdenDeCompra?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<OrdenDeCompra> Items, int Total)> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina);
    Task<bool> ExisteVivaPorRequisicionAsync(Guid requisicionId);
    Task<string> SiguienteCodigoAsync();
    Task<IReadOnlyList<OrdenDeCompra>> PorEstadoAsync(EstadoOrdenCompra? estado);
}
