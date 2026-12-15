using RomaPro.Application.Common;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Interfaces;

/// <summary>
/// Facturas del proveedor contra OC con conciliación automática (monto facturado vs
/// monto OC, con tolerancia configurable). Discrepancias requieren decisión manual.
/// Una OC puede tener N facturas (parciales); el total facturado vivo se muestra
/// contra el monto de la OC en el listado de conciliación.
/// </summary>
public interface IFacturaService
{
    Task<PagedResult<FacturaOCDto>> BuscarAsync(string? texto, string? estado, int pagina, int tamanoPagina);
    Task<FacturaOCDto?> ObtenerAsync(Guid id);
    Task<Result<FacturaOCDto>> RegistrarAsync(FacturaRegistrarInput input, Stream? archivo, string? nombreArchivo, string usuarioId);
    Task<Result> AceptarDiscrepanciaAsync(Guid facturaId, string comentario, string usuarioId);
    Task<Result> AnularAsync(Guid facturaId, string motivo, string usuarioId);
    Task<Result> RecalcularConciliacionAsync(Guid facturaId, string usuarioId);
    Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid facturaId);
    /// <summary>Resumen por estado para la bandeja de conciliación.</summary>
    Task<(int Registradas, int Conciliadas, int EnDiscrepancia, decimal TotalFacturadoVivo, decimal TotalOCVivo)> ResumenAsync();
}

public interface IFacturaRepository
{
    Task<FacturaOC?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<FacturaOC> Items, int Total)> BuscarAsync(string? texto, string? estado, int pagina, int tamanoPagina);
    /// <summary>¿Ya existe una factura viva del proveedor con ese número en esta OC?</summary>
    Task<bool> ExisteNumeroAsync(Guid ordenCompraId, string numeroFactura, Guid? excluyendoId = null);
    Task<string> SiguienteCodigoAsync();
    Task AgregarAsync(FacturaOC factura);
}
