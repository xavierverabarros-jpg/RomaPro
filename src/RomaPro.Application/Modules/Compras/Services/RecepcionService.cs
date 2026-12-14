using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Services;

/// <summary>
/// Recepciones detalladas. Reglas: OC Enviada o RecibidaParcial (no Recibida terminal,
/// no Anulada); la suma recibida por ítem no puede exceder lo pedido; una recepción
/// con todas las líneas en 0 se rechaza. Al registrar: crea la recepción con sus líneas
/// (historial), genera ingresos a Inventarios para los ítems con ArticuloId y avanza el
/// estado de la OC (RecibidaParcial si queda pendiente; Recibida si completa).
/// </summary>
public class RecepcionService(
    IRecepcionRepository recepciones,
    IOrdenDeCompraRepository ordenes,
    IInventarioIntegracionService inventario,
    IRepository<RecepcionOC> repoBase,
    IUnitOfWork uow,
    TimeProvider time) : IRecepcionService
{
    public async Task<IReadOnlyList<RecepcionOCDto>> PorOrdenAsync(Guid ordenCompraId)
    {
        var lista = await recepciones.PorOrdenAsync(ordenCompraId);
        return lista.Select(Mapear).ToList();
    }

    public async Task<Result<IReadOnlyList<ItemPendienteDto>>> PendientesAsync(Guid ordenCompraId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(ordenCompraId);
        if (orden is null) return Result<IReadOnlyList<ItemPendienteDto>>.Fallar("Orden de compra no encontrada.");
        if (orden.Estado is EstadoOrdenCompra.Recibida or EstadoOrdenCompra.Anulada)
            return Result<IReadOnlyList<ItemPendienteDto>>.Fallar($"La orden está en estado {orden.Estado} y no acepta más recepciones.");

        var historial = await recepciones.PorOrdenAsync(ordenCompraId);
        var acumulado = historial
            .SelectMany(r => r.Lineas)
            .GroupBy(l => l.RequisicionItemId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.CantidadRecibida));

        var pendientes = orden.Requisicion?.Items
            .Where(i => !i.Anulado)
            .OrderBy(i => i.Orden)
            .Select(i => new ItemPendienteDto(
                i.Id, i.Descripcion, i.ArticuloId, i.Cantidad,
                acumulado.TryGetValue(i.Id, out var a) ? a : 0m,
                i.Cantidad - (acumulado.TryGetValue(i.Id, out var b) ? b : 0m),
                i.PrecioUnitarioEstimado))
            .ToList();

        return Result<IReadOnlyList<ItemPendienteDto>>.Ok(pendientes!);
    }

    public async Task<Result<RecepcionOCDto>> RegistrarAsync(RecepcionRegistrarInput input, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(input.OrdenCompraId);
        if (orden is null) return Result<RecepcionOCDto>.Fallar("Orden de compra no encontrada.");
        if (orden.Estado is EstadoOrdenCompra.Recibida)
            return Result<RecepcionOCDto>.Fallar("La orden ya está Recibida (terminal).");
        if (orden.Estado is EstadoOrdenCompra.Anulada)
            return Result<RecepcionOCDto>.Fallar("La orden está Anulada.");
        if (orden.Estado == EstadoOrdenCompra.Emitida)
            return Result<RecepcionOCDto>.Fallar("La orden debe estar Enviada (o con recepción parcial) antes de recibir.");

        if (input.FechaRecepcion > DateTime.Today)
            return Result<RecepcionOCDto>.Fallar("La fecha de recepción no puede ser futura.");

        var items = orden.Requisicion?.Items.Where(i => !i.Anulado).ToDictionary(i => i.Id)
            ?? new Dictionary<Guid, RequisicionItem>();
        if (input.Lineas.Count == 0)
            return Result<RecepcionOCDto>.Fallar("La recepción debe incluir al menos una línea.");
        if (input.Lineas.Any(l => !items.ContainsKey(l.RequisicionItemId)))
            return Result<RecepcionOCDto>.Fallar("Línea de recepción con ítem que no pertenece a la orden.");

        // Acumulado previo + tope: la suma recibida no puede exceder lo pedido
        var historial = await recepciones.PorOrdenAsync(input.OrdenCompraId);
        var acumulado = historial.SelectMany(r => r.Lineas)
            .GroupBy(l => l.RequisicionItemId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.CantidadRecibida));

        foreach (var linea in input.Lineas)
        {
            if (linea.CantidadRecibida < 0)
                return Result<RecepcionOCDto>.Fallar("Las cantidades recibidas no pueden ser negativas.");
            var item = items[linea.RequisicionItemId];
            var previo = acumulado.TryGetValue(item.Id, out var a) ? a : 0m;
            if (previo + linea.CantidadRecibida > item.Cantidad)
                return Result<RecepcionOCDto>.Fallar(
                    $"Ítem '{item.Descripcion}': pedido {item.Cantidad}, recibido previamente {previo}, esta entrega {linea.CantidadRecibida} excede el pedido.");
            if (linea.CostoUnitarioReal.HasValue && linea.CostoUnitarioReal.Value < 0)
                return Result<RecepcionOCDto>.Fallar("Los costos unitarios reales no pueden ser negativos.");
        }

        var totalEsta = input.Lineas.Sum(l => l.CantidadRecibida);
        if (totalEsta == 0)
            return Result<RecepcionOCDto>.Fallar("La recepción no puede tener todas las líneas en cero.");

        var recepcion = new RecepcionOC
        {
            Codigo = await recepciones.SiguienteCodigoAsync(),
            OrdenCompraId = input.OrdenCompraId,
            FechaRecepcion = input.FechaRecepcion,
            DocumentoProveedor = Truncar(input.DocumentoProveedor, 100),
            Observaciones = Truncar(input.Observaciones, 1000),
            BodegaDestinoId = input.BodegaDestinoId,
            RegistradoPor = usuarioId
        };
        foreach (var linea in input.Lineas)
        {
            var item = items[linea.RequisicionItemId];
            recepcion.Lineas.Add(new RecepcionOCLinea
            {
                RequisicionItemId = item.Id,
                CantidadPedida = item.Cantidad,
                CantidadRecibida = linea.CantidadRecibida,
                CostoUnitarioReal = linea.CostoUnitarioReal
            });
        }
        await recepciones.AgregarAsync(recepcion);

        // Estado de la OC: primera recepción → parcial (o completa si cubre todo); siguientes → completo si cubre
        var nuevoAcumulado = acumulado.ToDictionary(kv => kv.Key, kv => kv.Value);
        foreach (var linea in input.Lineas)
            nuevoAcumulado[linea.RequisicionItemId] = (nuevoAcumulado.TryGetValue(linea.RequisicionItemId, out var v) ? v : 0m) + linea.CantidadRecibida;
        var completa = items.Values.All(i => nuevoAcumulado.TryGetValue(i.Id, out var v) && v >= i.Cantidad);

        try
        {
            orden.MarcarRecibida(!completa, usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex)
        {
            return Result<RecepcionOCDto>.Fallar(ex.Message);
        }

        await uow.GuardarCambiosAsync();

        // Ingresos a Inventarios por ítem con ArticuloId (solo si la OC terminó completa,
        // igual que el flujo clásico; el reintento manual sigue disponible desde la OC)
        if (orden.Estado == EstadoOrdenCompra.Recibida)
        {
            var ingreso = await inventario.RegistrarIngresoDesdeOrdenAsync(input.OrdenCompraId, usuarioId);
            if (!ingreso.Exito)
                return Result<RecepcionOCDto>.Fallar("Orden recibida, pero falló el ingreso a inventarios: " + ingreso.Error +
                    " El reintento es seguro (no duplica stock).");
        }

        var ficha = await recepciones.ObtenerConDetallesAsync(recepcion.Id);
        return Result<RecepcionOCDto>.Ok(Mapear(ficha!));
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);

    public static RecepcionOCDto Mapear(RecepcionOC r) => new(
        r.Id, r.Codigo, r.OrdenCompraId, r.OrdenCompra?.Codigo ?? "",
        r.FechaRecepcion, r.DocumentoProveedor, r.Observaciones, r.RegistradoPor,
        r.BodegaDestinoId, r.BodegaDestino?.Nombre,
        r.Lineas.OrderBy(l => l.RequisicionItem.Orden).Select(l => new RecepcionLineaDto(
            l.Id, l.RequisicionItemId, l.RequisicionItem?.Descripcion ?? "",
            l.CantidadPedida, l.CantidadRecibida, l.CostoUnitarioReal, l.Observaciones)).ToList());
}
