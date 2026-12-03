using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Infrastructure.Integracion;

/// <summary>
/// Ingreso automático a inventario desde OC Recibida (completa).
/// Implementado en Infrastructure para consumir repos de Compras e Inventarios
/// sin ciclo DI: Application define el puerto, Infrastructure lo materializa.
/// Idempotente por OrdenCompraId.
/// </summary>
public class InventarioIntegracionService(
    IOrdenDeCompraRepository ordenes,
    IArticuloRepository articulos,
    IMovimientoInventarioRepository movimientos,
    IBodegaRepository bodegas,
    IUnitOfWork uow,
    TimeProvider time) : IInventarioIntegracionService
{
    public async Task<Result> RegistrarIngresoDesdeOrdenAsync(Guid ordenCompraId, string usuarioId)
    {
        // Idempotencia: ya procesada no duplica
        if (await movimientos.ExisteMovimientoPorOrdenAsync(ordenCompraId))
            return Result.Ok();

        var orden = await ordenes.ObtenerConDetallesAsync(ordenCompraId);
        if (orden is null) return Result.Fallar("Orden de compra no encontrada.");
        if (orden.Estado != Domain.Entities.Compras.EstadoOrdenCompra.Recibida)
            return Result.Fallar("Solo las órdenes Recibidas (completas) generan ingreso a inventario.");

        var bodega = await bodegas.PrincipalAsync();
        if (bodega is null)
            return Result.Fallar("No hay bodega principal configurada para recibir el stock.");

        var ahora = time.GetUtcNow().UtcDateTime;
        var conArticulo = orden.Requisicion?.Items.Where(i => i.ArticuloId.HasValue && !i.Anulado).ToList()
                          ?? new List<Domain.Entities.Compras.RequisicionItem>();

        var sinArticulo = (orden.Requisicion?.Items.Count(i => !i.Anulado) ?? 0) - conArticulo.Count;

        foreach (var item in conArticulo)
        {
            var movimiento = MovimientoInventario.Crear(
                TipoMovimientoInventario.Ingreso,
                item.ArticuloId!.Value,
                bodega.Id,
                null,
                item.Cantidad,
                item.PrecioUnitarioEstimado, // Σ(cant·precio) == OC.MontoTotal: preserva costos relativos
                orden.Codigo,                 // DocumentoOrigen
                $"Ingreso automático desde OC",
                usuarioId,
                orden.RecibidaFecha ?? ahora);
            movimiento.Codigo = await movimientos.SiguienteCodigoAsync();
            movimiento.OrdenCompraId = orden.Id;

            // Kardex CPP
            var saldo = await movimientos.UltimaLineaAsync(item.ArticuloId.Value, bodega.Id);
            var (cpp, saldoCant, saldoValor) = CalculadoraCpp.AplicarEntrada(
                saldo?.SaldoCantidad ?? 0, saldo?.SaldoValor ?? 0,
                item.Cantidad, item.PrecioUnitarioEstimado);
            var linea = new KardexLinea
            {
                MovimientoId = movimiento.Id, ArticuloId = item.ArticuloId.Value,
                BodegaId = bodega.Id, Fecha = movimiento.Fecha,
                Tipo = TipoMovimientoInventario.Ingreso, Entrada = item.Cantidad,
                CostoUnitario = item.PrecioUnitarioEstimado,
                CostoTotal = Math.Round(item.Cantidad * item.PrecioUnitarioEstimado, 2),
                SaldoCantidad = saldoCant, SaldoValor = saldoValor, CostoPromedio = cpp,
                DocumentoOrigen = orden.Codigo
            };

            await movimientos.AgregarDirectoAsync(movimiento, linea);
        }

        await uow.GuardarCambiosAsync();
        return sinArticulo > 0
            ? Result.Ok() // el mensaje de ítems saltados lo arma el caller si lo necesita
            : Result.Ok();
    }
}
