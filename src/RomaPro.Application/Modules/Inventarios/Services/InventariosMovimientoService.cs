using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Application.Modules.Inventarios.Services;

/// <summary>
/// Registro de movimientos con kardex CPP. El stock y el costo de las salidas
/// se determinan desde las líneas del kardex (CalculadoraCpp), nunca del input.
/// </summary>
public class MovimientoInventarioService(
    IMovimientoInventarioRepository movimientos,
    IArticuloRepository articulos,
    IBodegaRepository bodegas,
    IRepository<MovimientoInventario> repoBase,
    IRepository<KardexLinea> repoKardex,
    IUnitOfWork uow,
    TimeProvider time) : IMovimientoInventarioService
{
    public async Task<PagedResult<MovimientoDto>> BuscarAsync(MovimientoFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await movimientos.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<MovimientoDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<Result<MovimientoDto>> RegistrarAsync(MovimientoInput input, string usuarioId)
    {
        var articulo = await articulos.ObtenerFichaAsync(input.ArticuloId);
        if (articulo is null) return Result<MovimientoDto>.Fallar("Artículo no encontrado.");
        if (!articulo.Activo) return Result<MovimientoDto>.Fallar("El artículo está Inactivo.");

        var bodega = await bodegas.ObtenerConUbicacionesAsync(input.BodegaId);
        if (bodega is null) return Result<MovimientoDto>.Fallar("Bodega no encontrada.");

        Bodega? bodegaDestino = null;
        if (input.BodegaDestinoId.HasValue)
        {
            bodegaDestino = await bodegas.ObtenerConUbicacionesAsync(input.BodegaDestinoId.Value);
            if (bodegaDestino is null) return Result<MovimientoDto>.Fallar("Bodega destino no encontrada.");
        }

        // Validación de stock para salidas (sobre kardex de la bodega origen)
        if (input.Tipo.EsSalida())
        {
            var stockOrigen = await movimientos.StockAsync(input.ArticuloId, input.BodegaId);
            if (stockOrigen < input.Cantidad)
                return Result<MovimientoDto>.Fallar($"Stock insuficiente en {bodega.Nombre}: disponible {stockOrigen}, requerido {input.Cantidad}.");
        }

        var ahora = time.GetUtcNow().UtcDateTime;
        MovimientoInventario movimiento;
        try
        {
            movimiento = MovimientoInventario.Crear(input.Tipo, input.ArticuloId, input.BodegaId,
                input.BodegaDestinoId, input.Cantidad, input.CostoUnitario,
                input.DocumentoOrigen, input.Observaciones, usuarioId, ahora,
                input.Lote, input.NumeroSerie, input.FechaVencimiento);
        }
        catch (InvalidOperationException ex)
        {
            // Reglas de la fábrica (serie solo cantidad 1, etc.): error de negocio, no de servidor
            return Result<MovimientoDto>.Fallar(ex.Message);
        }
        movimiento.Codigo = await movimientos.SiguienteCodigoAsync();

        // Kardex: generar línea(s) con CPP
        var lineas = await GenerarKardexAsync(movimiento, articulo, bodega, bodegaDestino, usuarioId);

        await repoBase.AgregarAsync(movimiento);
        foreach (var linea in lineas) await repoKardex.AgregarAsync(linea);
        await uow.GuardarCambiosAsync();
        return Result<MovimientoDto>.Ok(Mapear(movimiento));
    }

    /// <summary>Genera las líneas de kardex aplicando CPP. Transferencia = 2 líneas.
    /// Copia la trazabilidad lote/serie del movimiento a cada línea.</summary>
    private async Task<List<KardexLinea>> GenerarKardexAsync(
        MovimientoInventario movimiento, Articulo articulo, Bodega bodega, Bodega? bodegaDestino, string usuarioId)
    {
        var lineas = new List<KardexLinea>();
        var fecha = movimiento.Fecha;

        if (movimiento.Tipo == TipoMovimientoInventario.Transferencia)
        {
            // Salida en origen (CPP vigente del origen)
            var saldoOrigen = await movimientos.UltimaLineaAsync(movimiento.ArticuloId, movimiento.BodegaId);
            var (cuSalida, costoTotalSalida, saldoCantOrigen, saldoValorOrigen) = CalculadoraCpp.AplicarSalida(
                saldoOrigen?.SaldoCantidad ?? 0, saldoOrigen?.SaldoValor ?? 0,
                saldoOrigen?.CostoPromedio ?? 0, movimiento.Cantidad);
            lineas.Add(new KardexLinea
            {
                MovimientoId = movimiento.Id, ArticuloId = movimiento.ArticuloId,
                BodegaId = movimiento.BodegaId, Fecha = fecha,
                Tipo = movimiento.Tipo, Salida = movimiento.Cantidad,
                CostoUnitario = cuSalida, CostoTotal = costoTotalSalida,
                SaldoCantidad = saldoCantOrigen, SaldoValor = saldoValorOrigen,
                CostoPromedio = saldoOrigen?.CostoPromedio ?? 0,
                DocumentoOrigen = movimiento.DocumentoOrigen,
                Lote = movimiento.Lote,
                NumeroSerie = movimiento.NumeroSerie,
                FechaVencimiento = movimiento.FechaVencimiento
            });

            // Entrada en destino (mismo costo unitario; recosteando el CPP destino)
            var saldoDestino = await movimientos.UltimaLineaAsync(movimiento.ArticuloId, movimiento.BodegaDestinoId!.Value);
            var (cppDestino, saldoCantDestino, saldoValorDestino) = CalculadoraCpp.AplicarEntrada(
                saldoDestino?.SaldoCantidad ?? 0, saldoDestino?.SaldoValor ?? 0,
                movimiento.Cantidad, cuSalida);
            lineas.Add(new KardexLinea
            {
                MovimientoId = movimiento.Id, ArticuloId = movimiento.ArticuloId,
                BodegaId = movimiento.BodegaDestinoId.Value, Fecha = fecha,
                Tipo = movimiento.Tipo, Entrada = movimiento.Cantidad,
                CostoUnitario = cuSalida, CostoTotal = Math.Round(movimiento.Cantidad * cuSalida, 2),
                SaldoCantidad = saldoCantDestino, SaldoValor = saldoValorDestino,
                CostoPromedio = cppDestino,
                DocumentoOrigen = movimiento.DocumentoOrigen,
                Lote = movimiento.Lote,
                NumeroSerie = movimiento.NumeroSerie,
                FechaVencimiento = movimiento.FechaVencimiento
            });
        }
        else if (movimiento.Tipo.EsEntrada())
        {
            var saldo = await movimientos.UltimaLineaAsync(movimiento.ArticuloId, movimiento.BodegaId);
            var (cpp, saldoCant, saldoValor) = CalculadoraCpp.AplicarEntrada(
                saldo?.SaldoCantidad ?? 0, saldo?.SaldoValor ?? 0,
                movimiento.Cantidad, movimiento.CostoUnitario!.Value);
            lineas.Add(new KardexLinea
            {
                MovimientoId = movimiento.Id, ArticuloId = movimiento.ArticuloId,
                BodegaId = movimiento.BodegaId, Fecha = fecha,
                Tipo = movimiento.Tipo, Entrada = movimiento.Cantidad,
                CostoUnitario = movimiento.CostoUnitario.Value,
                CostoTotal = Math.Round(movimiento.Cantidad * movimiento.CostoUnitario.Value, 2),
                SaldoCantidad = saldoCant, SaldoValor = saldoValor, CostoPromedio = cpp,
                DocumentoOrigen = movimiento.DocumentoOrigen,
                Lote = movimiento.Lote,
                NumeroSerie = movimiento.NumeroSerie,
                FechaVencimiento = movimiento.FechaVencimiento
            });
        }
        else // Egreso / AjusteNegativo
        {
            var saldo = await movimientos.UltimaLineaAsync(movimiento.ArticuloId, movimiento.BodegaId);
            var (cu, costoTotal, saldoCant, saldoValor) = CalculadoraCpp.AplicarSalida(
                saldo?.SaldoCantidad ?? 0, saldo?.SaldoValor ?? 0,
                saldo?.CostoPromedio ?? 0, movimiento.Cantidad);
            lineas.Add(new KardexLinea
            {
                MovimientoId = movimiento.Id, ArticuloId = movimiento.ArticuloId,
                BodegaId = movimiento.BodegaId, Fecha = fecha,
                Tipo = movimiento.Tipo, Salida = movimiento.Cantidad,
                CostoUnitario = cu, CostoTotal = costoTotal,
                SaldoCantidad = saldoCant, SaldoValor = saldoValor,
                CostoPromedio = saldo?.CostoPromedio ?? 0,
                DocumentoOrigen = movimiento.DocumentoOrigen,
                Lote = movimiento.Lote,
                NumeroSerie = movimiento.NumeroSerie,
                FechaVencimiento = movimiento.FechaVencimiento
            });
        }

        return lineas;
    }

    public static MovimientoDto Mapear(MovimientoInventario m) => new(
        m.Id, m.Codigo, m.Tipo.ToString(), m.ArticuloId, m.Articulo?.Nombre ?? "",
        m.BodegaId, m.Bodega?.Nombre ?? "", m.BodegaDestinoId, m.BodegaDestino?.Nombre,
        m.Cantidad, m.CostoUnitario, m.DocumentoOrigen, m.Observaciones, m.RegistradoPor, m.Fecha,
        m.Lote, m.NumeroSerie, m.FechaVencimiento, m.ConteoFisicoId);
}
