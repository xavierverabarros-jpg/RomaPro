using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Services;

public class OrdenCompraService(
    IOrdenDeCompraRepository ordenes,
    IRequisicionRepository requisiciones,
    IAsociadoRepository asociados,
    ICatalogoRepository<TipoAsociado> tiposAsociado,
    IRepository<OrdenDeCompra> repoBase,
    IInventarioIntegracionService inventario,
    IUnitOfWork uow,
    TimeProvider time) : IOrdenCompraService
{
    public async Task<PagedResult<OrdenCompraDto>> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await ordenes.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<OrdenCompraDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<OrdenCompraDto?> ObtenerAsync(Guid id)
    {
        var o = await ordenes.ObtenerConDetallesAsync(id);
        return o is null ? null : Mapear(o);
    }

    public async Task<Result<OrdenCompraDto>> EmitirAsync(OrdenCompraInput input, string usuarioId)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(input.RequisicionId);
        if (requisicion is null)
            return Result<OrdenCompraDto>.Fallar("Requisición no encontrada.");
        if (requisicion.Estado != EstadoRequisicion.Aprobada)
            return Result<OrdenCompraDto>.Fallar("Solo se pueden emitir órdenes sobre requisiciones Aprobadas.");
        if (await ordenes.ExisteVivaPorRequisicionAsync(input.RequisicionId))
            return Result<OrdenCompraDto>.Fallar("Esta requisición ya tiene una orden de compra activa.");

        var errorProv = await ValidarProveedorActivoAsync(input.AsociadoId);
        if (errorProv != null) return Result<OrdenCompraDto>.Fallar(errorProv);

        if (input.FechaOrden > DateTime.Today)
            return Result<OrdenCompraDto>.Fallar("La fecha de la orden no puede ser futura.");

        var orden = new OrdenDeCompra
        {
            Codigo = await ordenes.SiguienteCodigoAsync(),
            RequisicionId = input.RequisicionId,
            AsociadoId = input.AsociadoId,
            FechaOrden = input.FechaOrden,
            MontoTotal = requisicion.MontoTotal,
            Estado = EstadoOrdenCompra.Emitida,
            Observaciones = input.Observaciones?.Length > 500 ? input.Observaciones[..500] : input.Observaciones
        };
        await repoBase.AgregarAsync(orden);
        await uow.GuardarCambiosAsync();
        var ficha = await ordenes.ObtenerConDetallesAsync(orden.Id);
        return Result<OrdenCompraDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> MarcarEnviadaAsync(Guid id, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        try
        {
            orden.Enviar(usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> MarcarRecibidaAsync(Guid id, bool parcial, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        try
        {
            orden.MarcarRecibida(parcial, usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();

        // Ingreso automático a inventarios (solo recepción completa). Idempotente:
        // si falla, la OC queda Recibida (terminal) y el reintento es seguro.
        if (!parcial)
        {
            var ingreso = await inventario.RegistrarIngresoDesdeOrdenAsync(id, usuarioId);
            if (!ingreso.Exito)
                return Result.Fallar("Orden recibida, pero falló el ingreso a inventarios: " + ingreso.Error +
                    " El reintento es seguro (no duplica stock).");
        }
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid id, string motivo, string usuarioId)
    {
        var orden = await ordenes.ObtenerConDetallesAsync(id);
        if (orden is null) return Result.Fallar("Orden no encontrada.");
        try
        {
            orden.Anular(motivo, usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<IReadOnlyList<OrdenPorEstadoDto>> ResumenPorEstadoAsync()
    {
        var todas = await ordenes.PorEstadoAsync(null);
        return todas
            .GroupBy(o => o.Estado)
            .Select(g => new OrdenPorEstadoDto(
                g.Key.ToString(), g.Count(), Math.Round(g.Sum(o => o.MontoTotal), 2)))
            .OrderBy(e => e.Estado)
            .ToList();
    }

    public async Task<IReadOnlyList<OrdenCompraDto>> PorEstadoAsync(EstadoOrdenCompra? estado)
    {
        var lista = await ordenes.PorEstadoAsync(estado);
        return lista.Select(Mapear).ToList();
    }

    private async Task<string?> ValidarProveedorActivoAsync(Guid asociadoId)
    {
        var asociado = await asociados.ObtenerFichaAsync(asociadoId);
        if (asociado is null) return "El proveedor indicado no existe.";
        if (asociado.Estado != EstadoAsociado.Activo)
            return $"El proveedor '{asociado.RazonSocial}' no está Activo.";
        var tipoProveedor = (await tiposAsociado.ListarAsync(t => t.Nombre == "Proveedor" && !t.Anulado)).FirstOrDefault();
        if (tipoProveedor is null) return "El catálogo de proveedores no está configurado.";
        if (!asociado.Tipos.Any(t => t.TipoAsociadoId == tipoProveedor.Id))
            return $"'{asociado.RazonSocial}' no está clasificado como Proveedor.";
        return null;
    }

    public static OrdenCompraDto Mapear(OrdenDeCompra o) => new(
        o.Id, o.Codigo, o.RequisicionId, o.Requisicion?.Codigo ?? "",
        o.AsociadoId, o.Asociado?.RazonSocial ?? "", o.FechaOrden, o.MontoTotal,
        o.Estado.ToString(), o.Observaciones,
        o.EnviadaPor, o.EnviadaFecha, o.RecibidaPor, o.RecibidaFecha,
        o.AnuladaPor, o.MotivoAnulacion);
}

/// <summary>Selectores para la pantalla de emisión de OC (requisiciones sin OC + proveedores activos).</summary>
public class ComprasSelectorService(
    IRequisicionRepository requisiciones,
    IOrdenDeCompraRepository ordenes,
    IAsociadoRepository asociados,
    ICatalogoRepository<ConfiguracionCompras> configuraciones,
    ICatalogoRepository<TipoAsociado> tiposAsociado) : IComprasSelectorService
{
    public async Task<IReadOnlyList<(Guid Id, string Codigo, decimal MontoTotal)>> RequisicionesAprobadasSinOrdenAsync()
    {
        var lista = await requisiciones.AprobadasSinOrdenAsync();
        return lista.Select(r => (r.Id, r.Codigo, r.MontoTotal)).ToList();
    }

    public async Task<IReadOnlyList<(Guid Id, string RazonSocial)>> ProveedoresActivosAsync()
    {
        var tipoProveedor = (await tiposAsociado.ListarAsync(t => t.Nombre == "Proveedor" && !t.Anulado)).FirstOrDefault();
        if (tipoProveedor is null) return Array.Empty<(Guid, string)>();
        var (items, _) = await asociados.BuscarAsync(
            new AsociadoFiltro(null, tipoProveedor.Id, EstadoAsociado.Activo), 1, 500);
        return items.Select(a => (a.Id, a.RazonSocial)).ToList();
    }

    public async Task<(decimal Nivel1Hasta, decimal Nivel2Hasta)> ObtenerConfiguracionAsync()
    {
        var config = (await configuraciones.ListarAsync(c => !c.Anulado)).FirstOrDefault();
        return (config?.Nivel1HastaMonto ?? 1000m, config?.Nivel2HastaMonto ?? 5000m);
    }

    // Referencia a ordenes mantenida para queries futuras del selector (p. ej. mostrar OC ya emitidas)
    private IOrdenDeCompraRepository AccesoOrdenes => ordenes;
}
