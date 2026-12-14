using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Application.Modules.Inventarios.Services;

/// <summary>
/// Conteos físicos: abrir fija el snapshot de stock del sistema (kardex), contar
/// registra lo físico por línea, cerrar genera los ajustes por diferencia (Ajuste
/// Positivo/Negativo con kardex CPP, idempotente por ConteoFisicoId). Solo las
/// líneas contadas con diferencia ≠ 0 generan ajuste.
/// </summary>
public class ConteoFisicoService(
    IConteoFisicoRepository conteos,
    IMovimientoInventarioRepository movimientos,
    IArticuloRepository articulos,
    IBodegaRepository bodegas,
    IRepository<ConteoFisico> repoBase,
    IRepository<ConteoFisicoLinea> repoLineas,
    IUnitOfWork uow,
    TimeProvider time) : IConteoFisicoService
{
    public async Task<PagedResult<ConteoFisicoDto>> BuscarAsync(int pagina, int tamanoPagina, string? estado = null)
    {
        var (items, total) = await conteos.BuscarAsync(pagina, tamanoPagina, estado);
        return new PagedResult<ConteoFisicoDto>
        {
            Items = items.Select(MapearLista).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<ConteoFisicoDto?> ObtenerAsync(Guid id)
    {
        var c = await conteos.ObtenerConDetallesAsync(id);
        return c is null ? null : Mapear(c);
    }

    public async Task<Result<ConteoFisicoDto>> AbrirAsync(ConteoAbrirInput input, string usuarioId)
    {
        var bodega = await bodegas.ObtenerConUbicacionesAsync(input.BodegaId);
        if (bodega is null) return Result<ConteoFisicoDto>.Fallar("Bodega no encontrada.");

        // ¿Ya hay un conteo abierto para esta bodega? (evita ajustes cruzados)
        var (abiertos, _) = await conteos.BuscarAsync(1, 50, "Abierto");
        if (abiertos.Any(c => c.BodegaId == input.BodegaId))
            return Result<ConteoFisicoDto>.Fallar($"Ya existe un conteo Abierto para la bodega {bodega.Nombre}. Ciérrelo o anúlelo antes de abrir otro.");

        // Cargar artículos: con stock en esa bodega, o todos los activos
        var stock = await movimientos.StockPorBodegaAsync(input.BodegaId);
        var articulosDestino = new List<(Guid Id, string Codigo, string Nombre, decimal StockSistema)>();

        if (input.SoloConStock)
        {
            var fichas = new Dictionary<Guid, (string Codigo, string Nombre)>();
            foreach (var s in stock.GroupBy(x => new { x.ArticuloId, x.Codigo, x.Articulo }))
            {
                fichas[s.Key.ArticuloId] = (s.Key.Codigo, s.Key.Articulo);
                articulosDestino.Add((s.Key.ArticuloId, s.Key.Codigo, s.Key.Articulo,
                    s.Sum(x => x.Stock)));
            }
            if (articulosDestino.Count == 0)
                return Result<ConteoFisicoDto>.Fallar("La bodega no tiene stock registrado para ningún artículo.");
        }
        else
        {
            var activos = await articulos.ActivosAsync();
            var stockPorArticulo = stock.GroupBy(x => x.ArticuloId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Stock));
            foreach (var a in activos)
                articulosDestino.Add((a.Id, a.Codigo, a.Nombre,
                    stockPorArticulo.TryGetValue(a.Id, out var st) ? st : 0m));
        }

        var conteo = new ConteoFisico
        {
            Codigo = await conteos.SiguienteCodigoAsync(),
            BodegaId = input.BodegaId,
            Estado = EstadoConteoFisico.Abierto,
            Observaciones = input.Observaciones?.Length > 1000 ? input.Observaciones[..1000] : input.Observaciones
        };
        foreach (var (id, _, _, stockSistema) in articulosDestino.OrderBy(a => a.Codigo))
        {
            conteo.Lineas.Add(new ConteoFisicoLinea
            {
                ArticuloId = id,
                CantidadSistema = stockSistema
            });
        }

        await repoBase.AgregarAsync(conteo);
        await uow.GuardarCambiosAsync();
        var ficha = await conteos.ObtenerConDetallesAsync(conteo.Id);
        return Result<ConteoFisicoDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> ContarAsync(Guid conteoId, Guid lineaId, ConteoContarInput input, string usuarioId)
    {
        var conteo = await conteos.ObtenerConDetallesAsync(conteoId);
        if (conteo is null) return Result.Fallar("Conteo no encontrado.");
        if (conteo.Estado != EstadoConteoFisico.Abierto)
            return Result.Fallar("Solo se puede contar en un conteo Abierto.");

        var linea = conteo.Lineas.FirstOrDefault(l => l.Id == lineaId && !l.Anulado);
        if (linea is null) return Result.Fallar("Línea de conteo no encontrada.");

        try { linea.Contar(input.CantidadFisica, input.Observaciones); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CerrarAsync(Guid conteoId, string usuarioId)
    {
        var conteo = await conteos.ObtenerConDetallesAsync(conteoId);
        if (conteo is null) return Result.Fallar("Conteo no encontrado.");

        // Idempotencia: si ya se generaron los ajustes, no duplicar
        if (await conteos.TieneAjustesAsync(conteoId))
            return Result.Fallar("Los ajustes de este conteo ya fueron generados (reintento bloqueado).");

        try { conteo.Cerrar(usuarioId, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }

        var ahora = time.GetUtcNow().UtcDateTime;
        var ajustesGenerados = 0;

        foreach (var linea in conteo.Lineas.Where(l => !l.Anulado && l.GeneraAjuste()))
        {
            var diferencia = linea.Diferencia!.Value;
            var esPositivo = diferencia > 0;

            // Costo del ajuste: CPP vigente (entradas requieren costo; salidas no aceptan)
            var ultima = await movimientos.UltimaLineaAsync(linea.ArticuloId, conteo.BodegaId);
            var cppVigente = ultima?.CostoPromedio ?? 0m;

            // Validación de stock para el ajuste negativo (defensa en profundidad)
            if (!esPositivo)
            {
                var stock = await movimientos.StockAsync(linea.ArticuloId, conteo.BodegaId);
                if (stock < Math.Abs(diferencia))
                    return Result.Fallar($"Stock insuficiente para el ajuste negativo del artículo {linea.Articulo.Codigo}: disponible {stock}, ajuste {Math.Abs(diferencia)}.");
            }

            var movimiento = MovimientoInventario.Crear(
                esPositivo ? TipoMovimientoInventario.AjustePositivo : TipoMovimientoInventario.AjusteNegativo,
                linea.ArticuloId,
                conteo.BodegaId,
                null,
                Math.Abs(diferencia),
                esPositivo ? cppVigente : null, // ajuste positivo entra al CPP vigente; negativo lo calcula el kardex
                conteo.Codigo,
                $"Ajuste por conteo físico {conteo.Codigo}",
                usuarioId,
                ahora);
            movimiento.Codigo = await movimientos.SiguienteCodigoAsync();
            movimiento.ConteoFisicoId = conteo.Id;

            // Línea de kardex con CPP
            KardexLinea lineaKardex;
            if (esPositivo)
            {
                var (cpp, saldoCant, saldoValor) = CalculadoraCpp.AplicarEntrada(
                    ultima?.SaldoCantidad ?? 0, ultima?.SaldoValor ?? 0,
                    Math.Abs(diferencia), cppVigente);
                lineaKardex = new KardexLinea
                {
                    MovimientoId = movimiento.Id, ArticuloId = linea.ArticuloId,
                    BodegaId = conteo.BodegaId, Fecha = ahora,
                    Tipo = TipoMovimientoInventario.AjustePositivo,
                    Entrada = Math.Abs(diferencia),
                    CostoUnitario = cppVigente,
                    CostoTotal = Math.Round(Math.Abs(diferencia) * cppVigente, 2),
                    SaldoCantidad = saldoCant, SaldoValor = saldoValor, CostoPromedio = cpp,
                    DocumentoOrigen = conteo.Codigo
                };
            }
            else
            {
                var (cu, costoTotal, saldoCant, saldoValor) = CalculadoraCpp.AplicarSalida(
                    ultima?.SaldoCantidad ?? 0, ultima?.SaldoValor ?? 0,
                    ultima?.CostoPromedio ?? 0, Math.Abs(diferencia));
                lineaKardex = new KardexLinea
                {
                    MovimientoId = movimiento.Id, ArticuloId = linea.ArticuloId,
                    BodegaId = conteo.BodegaId, Fecha = ahora,
                    Tipo = TipoMovimientoInventario.AjusteNegativo,
                    Salida = Math.Abs(diferencia),
                    CostoUnitario = cu, CostoTotal = costoTotal,
                    SaldoCantidad = saldoCant, SaldoValor = saldoValor,
                    CostoPromedio = ultima?.CostoPromedio ?? 0,
                    DocumentoOrigen = conteo.Codigo
                };
            }

            await movimientos.AgregarDirectoAsync(movimiento, lineaKardex);
            ajustesGenerados++;
        }

        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid conteoId, string motivo, string usuarioId)
    {
        var conteo = await conteos.ObtenerConDetallesAsync(conteoId);
        if (conteo is null) return Result.Fallar("Conteo no encontrado.");
        try { conteo.Anular(motivo, usuarioId, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    // ── mapeo ───────────────────────────────────────────────────────────────

    private static ConteoFisicoDto MapearLista(ConteoFisico c) => new(
        c.Id, c.Codigo, c.BodegaId, c.Bodega?.Nombre ?? "", c.Estado.ToString(),
        c.CerradoPor, c.CerradoFecha, c.MotivoAnulacion, c.Observaciones,
        c.Lineas.Count(l => !l.Anulado),
        c.Lineas.Count(l => !l.Anulado && l.CantidadFisica.HasValue),
        c.Lineas.Count(l => l.GeneraAjuste()),
        c.FechaCreacion, Array.Empty<ConteoLineaDto>());

    private static ConteoFisicoDto Mapear(ConteoFisico c) => new(
        c.Id, c.Codigo, c.BodegaId, c.Bodega?.Nombre ?? "", c.Estado.ToString(),
        c.CerradoPor, c.CerradoFecha, c.MotivoAnulacion, c.Observaciones,
        c.Lineas.Count(l => !l.Anulado),
        c.Lineas.Count(l => !l.Anulado && l.CantidadFisica.HasValue),
        c.Lineas.Count(l => l.GeneraAjuste()),
        c.FechaCreacion,
        c.Lineas.Where(l => !l.Anulado).OrderBy(l => l.Articulo.Codigo)
            .Select(l => new ConteoLineaDto(l.Id, l.ArticuloId, l.Articulo.Codigo,
                l.Articulo.Nombre, l.CantidadSistema, l.CantidadFisica, l.Diferencia, l.Observaciones))
            .ToList());
}
