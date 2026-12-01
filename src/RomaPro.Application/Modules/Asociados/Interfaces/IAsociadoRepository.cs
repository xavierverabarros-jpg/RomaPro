using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Interfaces;

/// <summary>Queries específicas del agregado Asociado que el repositorio genérico no cubre.</summary>
public interface IAsociadoRepository
{
    /// <summary>Búsqueda paginada por texto libre (razón social/código/identificación) + filtros estado/tipo.</summary>
    Task<(IReadOnlyList<Asociado> Items, int Total)> BuscarAsync(AsociadoFiltro filtro, int pagina, int tamanoPagina);
    Task<Asociado?> ObtenerFichaAsync(Guid id);
    /// <summary>Siguiente código correlativo ASO-000N.</summary>
    Task<string> SiguienteCodigoAsync();
}

public interface IDocumentoAsociadoRepository
{
    /// <summary>Documentos con vigencia por vencer/vencidos dentro de N días (para alertas).</summary>
    Task<IReadOnlyList<DocumentoAsociado>> PorVencerAsync(int dias);
}

public interface IHomologacionRepository
{
    Task<Homologacion?> ObtenerConItemsAsync(Guid id);
    Task<Homologacion?> ObtenerActivaAsync(Guid asociadoId);
}
