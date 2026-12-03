using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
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
    IOrdenTrabajoRepository ordenesTrabajo,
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

    /// <summary>
    /// Idempotente por OrdenTrabajoId. Genera un Egreso por cada repuesto de la OT
    /// (al CPP vigente por artículo+bodega) y devuelve el costo total consumido.
    /// Un solo SaveChanges: transacción implícita única.
    /// </summary>
    public async Task<Result<decimal>> RegistrarEgresosDesdeOrdenTrabajoAsync(Guid ordenTrabajoId, string usuarioId)
    {
        // Idempotencia: ya procesada devuelve el costo ya aplicado
        if (await movimientos.ExisteMovimientoPorOrdenTrabajoAsync(ordenTrabajoId))
            return Result<decimal>.Ok(await movimientos.CostoConsumidoPorOrdenTrabajoAsync(ordenTrabajoId));

        var orden = await ordenesTrabajo.ObtenerConDetallesAsync(ordenTrabajoId);
        if (orden is null) return Result<decimal>.Fallar("Orden de trabajo no encontrada.");
        if (orden.Estado != Domain.Entities.Mantenimiento.EstadoOrdenTrabajo.Completada)
            return Result<decimal>.Fallar("Solo las OT Completadas generan consumo de repuestos.");
        var repuestos = orden.Repuestos.Where(r => !r.Anulado).ToList();
        if (repuestos.Count == 0) return Result<decimal>.Ok(0m);

        var ahora = time.GetUtcNow().UtcDateTime;
        var costoAcumulado = 0m;

        foreach (var repuesto in repuestos)
        {
            // Defensa en profundidad: stock por (artículo, bodega)
            var stock = await movimientos.StockAsync(repuesto.ArticuloId, repuesto.BodegaId);
            var (cu, costoTotal, saldoCant, saldoValor) = CalculadoraCpp.AplicarSalida(
                stock, 0m, 0m, repuesto.Cantidad); // temporal; re-hecho con UltimaLinea abajo

            var ultima = await movimientos.UltimaLineaAsync(repuesto.ArticuloId, repuesto.BodegaId);
            (cu, costoTotal, saldoCant, saldoValor) = CalculadoraCpp.AplicarSalida(
                ultima?.SaldoCantidad ?? 0, ultima?.SaldoValor ?? 0,
                ultima?.CostoPromedio ?? 0, repuesto.Cantidad);

            var movimiento = MovimientoInventario.Crear(
                TipoMovimientoInventario.Egreso,
                repuesto.ArticuloId,
                repuesto.BodegaId,
                null,
                repuesto.Cantidad,
                null, // salidas sin costo manual: CPP manda
                orden.Codigo,
                $"Consumo OT {orden.Codigo}",
                usuarioId,
                ahora);
            movimiento.Codigo = await movimientos.SiguienteCodigoAsync();
            movimiento.OrdenTrabajoId = orden.Id;

            var linea = new KardexLinea
            {
                MovimientoId = movimiento.Id,
                ArticuloId = repuesto.ArticuloId,
                BodegaId = repuesto.BodegaId,
                Fecha = ahora,
                Tipo = TipoMovimientoInventario.Egreso,
                Salida = repuesto.Cantidad,
                CostoUnitario = cu,
                CostoTotal = costoTotal,
                SaldoCantidad = saldoCant,
                SaldoValor = saldoValor,
                CostoPromedio = ultima?.CostoPromedio ?? 0,
                DocumentoOrigen = orden.Codigo
            };

            await movimientos.AgregarDirectoAsync(movimiento, linea);
            costoAcumulado += costoTotal;
        }

        await uow.GuardarCambiosAsync();
        return Result<decimal>.Ok(Math.Round(costoAcumulado, 2));
    }
}
