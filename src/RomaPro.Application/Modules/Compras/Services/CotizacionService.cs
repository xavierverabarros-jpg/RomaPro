using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Application.Modules.Compras.Services;

/// <summary>
/// Cotizaciones por requisición. Reglas: solo requisiciones Aprobadas, solo proveedores
/// Activo tipo Proveedor (misma validación server-side que la OC), una cotización viva
/// por proveedor, adjudicación exclusiva (adjudicar desmarca las demás).
/// </summary>
public class CotizacionService(
    ICotizacionRepository cotizaciones,
    IRequisicionRepository requisiciones,
    IAsociadoRepository asociados,
    ICatalogoRepository<TipoAsociado> tiposAsociado,
    IRepository<Cotizacion> repoBase,
    IRepository<CotizacionDetalle> repoDetalles,
    IUnitOfWork uow,
    TimeProvider time) : ICotizacionService
{
    public async Task<IReadOnlyList<CotizacionDto>> PorRequisicionAsync(Guid requisicionId)
    {
        var lista = await cotizaciones.PorRequisicionAsync(requisicionId);
        return lista.Select(Mapear).ToList();
    }

    public async Task<PagedResult<RequisicionDto>> RequisicionesAprobadasAsync(int pagina, int tamanoPagina)
    {
        var (items, total) = await requisiciones.BuscarAsync(
            new RequisicionFiltro(null, null, EstadoRequisicion.Aprobada, null), pagina, tamanoPagina);
        return new PagedResult<RequisicionDto>
        {
            Items = items.Select(RequisicionService.Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<Result<CotizacionDto>> SolicitarAsync(CotizacionSolicitarInput input, string usuarioId)
    {
        var requisicion = await requisiciones.ObtenerConDetallesAsync(input.RequisicionId);
        if (requisicion is null) return Result<CotizacionDto>.Fallar("Requisición no encontrada.");
        if (requisicion.Estado != EstadoRequisicion.Aprobada)
            return Result<CotizacionDto>.Fallar("Solo se cotizan requisiciones Aprobadas.");

        var errorProv = await ValidarProveedorActivoAsync(input.AsociadoId);
        if (errorProv != null) return Result<CotizacionDto>.Fallar(errorProv);

        if (await cotizaciones.ExisteVivaAsync(input.RequisicionId, input.AsociadoId))
            return Result<CotizacionDto>.Fallar("Ya existe una cotización para este proveedor en la requisición.");

        var cotizacion = new Cotizacion
        {
            RequisicionId = input.RequisicionId,
            AsociadoId = input.AsociadoId,
            Estado = EstadoCotizacion.Solicitada,
            Observaciones = Truncar(input.Observaciones, 1000)
        };
        foreach (var item in requisicion.Items.Where(i => !i.Anulado).OrderBy(i => i.Orden))
        {
            cotizacion.Detalles.Add(new CotizacionDetalle
            {
                RequisicionItemId = item.Id,
                Cantidad = item.Cantidad
            });
        }
        await cotizaciones.AgregarAsync(cotizacion);
        await uow.GuardarCambiosAsync();
        var ficha = await cotizaciones.ObtenerConDetallesAsync(cotizacion.Id);
        return Result<CotizacionDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result<CotizacionDto>> RegistrarRespuestaAsync(Guid cotizacionId, CotizacionRespuestaInput input, string usuarioId)
    {
        var cotizacion = await cotizaciones.ObtenerConDetallesAsync(cotizacionId);
        if (cotizacion is null) return Result<CotizacionDto>.Fallar("Cotización no encontrada.");

        try
        {
            cotizacion.RegistrarRespuesta(input.PlazoEntregaDias, input.VigenciaHasta, input.Observaciones,
                time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result<CotizacionDto>.Fallar(ex.Message); }

        // Precios por detalle (los no enviados quedan en null = sin precio)
        foreach (var precio in input.Precios)
        {
            var detalle = cotizacion.Detalles.FirstOrDefault(d => d.Id == precio.DetalleId && !d.Anulado);
            if (detalle is null) return Result<CotizacionDto>.Fallar("Detalle de cotización inválido.");
            if (precio.PrecioCotizado < 0)
                return Result<CotizacionDto>.Fallar("Los precios cotizados no pueden ser negativos.");
            detalle.PrecioCotizado = precio.PrecioCotizado;
        }

        cotizacion.RecalcularCosto();
        await uow.GuardarCambiosAsync();
        var ficha = await cotizaciones.ObtenerConDetallesAsync(cotizacionId);
        return Result<CotizacionDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> DescartarAsync(Guid cotizacionId, string usuarioId)
    {
        var cotizacion = await cotizaciones.ObtenerConDetallesAsync(cotizacionId);
        if (cotizacion is null) return Result.Fallar("Cotización no encontrada.");
        try { cotizacion.Descartar(); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AdjudicarAsync(Guid cotizacionId, string usuarioId)
    {
        var cotizacion = await cotizaciones.ObtenerConDetallesAsync(cotizacionId);
        if (cotizacion is null) return Result.Fallar("Cotización no encontrada.");
        try { cotizacion.Adjudicar(usuarioId, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        // Adjudicación exclusiva: desmarca las otras vivas de la requisición
        var otras = await cotizaciones.PorRequisicionAsync(cotizacion.RequisicionId);
        foreach (var otra in otras.Where(o => o.Id != cotizacionId && o.Adjudicada))
            otra.Adjudicada = false;

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<IReadOnlyList<ComparativoFilaDto>> ComparativoAsync(Guid requisicionId)
    {
        var lista = await cotizaciones.PorRequisicionAsync(requisicionId);
        var itemsRequisicion = (await requisiciones.ObtenerConDetallesAsync(requisicionId))
            ?.Items.Count(i => !i.Anulado) ?? 0;

        return lista
            .Where(c => c.Estado == EstadoCotizacion.Recibida)
            .Select(c => new ComparativoFilaDto(
                c.Id, c.AsociadoId, c.Asociado?.RazonSocial ?? "",
                c.CostoTotal, c.PlazoEntregaDias, c.VigenciaHasta, c.Adjudicada,
                c.Detalles.Count(d => !d.Anulado && !d.PrecioCotizado.HasValue)))
            .OrderBy(f => f.CostoTotal ?? decimal.MaxValue)
            .ToList();
    }

    public async Task<Result> AnularAsync(Guid cotizacionId, string usuarioId)
    {
        var cotizacion = await cotizaciones.ObtenerConDetallesAsync(cotizacionId);
        if (cotizacion is null) return Result.Fallar("Cotización no encontrada.");
        if (cotizacion.Adjudicada)
            return Result.Fallar("No se puede anular una cotización adjudicada (adjudique otra primero).");
        repoBase.Anular(cotizacion);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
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

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);

    public static CotizacionDto Mapear(Cotizacion c) => new(
        c.Id, c.RequisicionId, c.Requisicion?.Codigo ?? "",
        c.AsociadoId, c.Asociado?.RazonSocial ?? "", c.Estado.ToString(),
        c.FechaRespuesta, c.PlazoEntregaDias, c.VigenciaHasta, c.Observaciones,
        c.CostoTotal, c.Adjudicada, c.AdjudicadaPor, c.AdjudicadaFecha,
        c.Detalles.Where(d => !d.Anulado).OrderBy(d => d.RequisicionItem.Orden)
            .Select(d => new CotizacionDetalleDto(
                d.Id, d.RequisicionItemId, d.RequisicionItem?.Descripcion ?? "",
                d.Cantidad, d.PrecioCotizado,
                d.PrecioCotizado.HasValue ? (decimal?)Math.Round(d.Cantidad * d.PrecioCotizado.Value, 2) : null))
            .ToList());
}
