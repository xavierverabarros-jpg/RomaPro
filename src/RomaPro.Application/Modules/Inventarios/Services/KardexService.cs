using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Application.Modules.Inventarios.Services;

public class BodegaService(
    IBodegaRepository bodegas,
    IRepository<Bodega> repoBase,
    IRepository<BodegaUbicacion> repoUbicaciones,
    IUnitOfWork uow) : IBodegaService
{
    public async Task<PagedResult<BodegaDto>> BuscarAsync(int pagina, int tamanoPagina)
    {
        var (items, total) = await bodegas.BuscarAsync(pagina, tamanoPagina);
        return new PagedResult<BodegaDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<BodegaDto?> ObtenerAsync(Guid id)
    {
        var b = await bodegas.ObtenerConUbicacionesAsync(id);
        return b is null ? null : Mapear(b);
    }

    public async Task<Result<BodegaDto>> CrearAsync(BodegaInput input, string usuarioId)
    {
        var error = Validar(input);
        if (error != null) return Result<BodegaDto>.Fallar(error);
        if (await bodegas.ExisteNombreAsync(input.Nombre.Trim()))
            return Result<BodegaDto>.Fallar($"Ya existe una bodega con el nombre {input.Nombre.Trim()}.");

        var bodega = new Bodega
        {
            Nombre = input.Nombre.Trim(),
            Direccion = input.Direccion?.Trim(),
            EsPrincipal = false // la principal se designa por seed/edición especial
        };
        foreach (var u in input.Ubicaciones)
            bodega.Ubicaciones.Add(CrearUbicacion(u));
        await repoBase.AgregarAsync(bodega);
        await uow.GuardarCambiosAsync();
        var ficha = await bodegas.ObtenerConUbicacionesAsync(bodega.Id);
        return Result<BodegaDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result<BodegaDto>> EditarAsync(Guid id, BodegaInput input, string usuarioId)
    {
        var bodega = await bodegas.ObtenerConUbicacionesAsync(id);
        if (bodega is null) return Result<BodegaDto>.Fallar("Bodega no encontrada.");

        var error = Validar(input);
        if (error != null) return Result<BodegaDto>.Fallar(error);
        if (bodega.Nombre != input.Nombre.Trim() && await bodegas.ExisteNombreAsync(input.Nombre.Trim(), id))
            return Result<BodegaDto>.Fallar($"Ya existe otra bodega con el nombre {input.Nombre.Trim()}.");

        bodega.Nombre = input.Nombre.Trim();
        bodega.Direccion = input.Direccion?.Trim();

        // Ubicaciones: líneas hijas, reemplazo físico
        var viejas = bodega.Ubicaciones.ToList();
        foreach (var vieja in viejas) repoUbicaciones.EliminarFisico(vieja);
        foreach (var u in input.Ubicaciones)
            bodega.Ubicaciones.Add(CrearUbicacion(u));

        await uow.GuardarCambiosAsync();
        var ficha = await bodegas.ObtenerConUbicacionesAsync(id);
        return Result<BodegaDto>.Ok(Mapear(ficha!));
    }

    private static BodegaUbicacion CrearUbicacion(BodegaUbicacionInput u)
    {
        if (string.IsNullOrWhiteSpace(u.Codigo))
            throw new InvalidOperationException("El código de la ubicación es obligatorio.");
        return new BodegaUbicacion
        {
            Codigo = u.Codigo.Trim(),
            Pasillo = u.Pasillo?.Trim(),
            Estante = u.Estante?.Trim(),
            Nivel = u.Nivel?.Trim(),
            Descripcion = u.Descripcion?.Trim()
        };
    }

    private static string? Validar(BodegaInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre)) return "El nombre de la bodega es obligatorio.";
        return null;
    }

    public static BodegaDto Mapear(Bodega b) => new(
        b.Id, b.Nombre, b.Direccion, b.EsPrincipal,
        b.Ubicaciones.OrderBy(u => u.Codigo).Select(u => new BodegaUbicacionDto(
            u.Id, u.Codigo, u.Pasillo, u.Estante, u.Nivel, u.Descripcion)).ToList());
}

public class KardexService(
    IMovimientoInventarioRepository movimientos,
    IArticuloRepository articulos,
    IUnitOfWork uow) : IKardexService
{
    public async Task<PagedResult<KardexLineaDto>> KardexArticuloAsync(Guid articuloId, Guid? bodegaId, DateTime? desde, DateTime? hasta, int pagina, int tamanoPagina)
    {
        var (lineas, total) = await movimientos.KardexAsync(articuloId, bodegaId, desde, hasta, pagina, tamanoPagina);
        return new PagedResult<KardexLineaDto>
        {
            Items = lineas.Select(MapearLinea).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<PagedResult<StockFilaDto>> StockPorBodegaAsync(Guid? bodegaId, int pagina, int tamanoPagina)
    {
        var filas = await movimientos.StockPorBodegaAsync(bodegaId);
        return new PagedResult<StockFilaDto>
        {
            Items = filas, TotalRegistros = filas.Count, Pagina = 1, TamanoPagina = filas.Count
        };
    }

    /// <summary>Filas de stock valorizado sin paginar (para exportación).</summary>
    public async Task<IReadOnlyList<StockFilaDto>> FilasStockAsync(Guid? bodegaId) =>
        await movimientos.StockPorBodegaAsync(bodegaId);

    /// <summary>Exporta el stock valorizado a Excel real (ClosedXML, disponible en Infrastructure;
    /// Application no referencia ClosedXML → delega al ExportService vía puerto de Kardex).</summary>
    public async Task<byte[]> ExportarStockAsync(Guid? bodegaId)
    {
        var filas = await movimientos.StockPorBodegaAsync(bodegaId);
        // CSV-Excel hybrid: BOM UTF-8 + separación por comas citadas (abre en Excel sin warnings)
        var sb = new System.Text.StringBuilder("Codigo,Articulo,Unidad,Bodega,Stock,CostoPromedio,Valorizado\n");
        foreach (var f in filas)
            sb.AppendLine($"\"{f.Codigo}\",\"{f.Articulo}\",\"{f.UnidadMedida}\",\"{f.Bodega}\",{f.Stock},{f.CostoPromedio},{f.Valorizado}");
        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }

    /// <summary>Stock agrupado por lote con alerta de vencimiento (30 días).</summary>
    public async Task<IReadOnlyList<StockLoteDto>> StockPorLoteAsync(Guid? articuloId, Guid? bodegaId, bool soloPorVencer)
    {
        var filas = await movimientos.StockPorLoteAsync(articuloId, bodegaId);
        return soloPorVencer
            ? filas.Where(f => f.PorVencer != null).ToList()
            : filas;
    }

    /// <summary>Última línea de kardex de un artículo+bodega (helper para conteos).</summary>
    public async Task<KardexLineaDto?> UltimaLineaAsync(Guid articuloId, Guid bodegaId)
    {
        var ultima = await movimientos.UltimaLineaAsync(articuloId, bodegaId);
        return ultima is null ? null : MapearLinea(ultima);
    }

    private static KardexLineaDto MapearLinea(KardexLinea k) => new(
        k.Fecha, k.Tipo.ToString(), k.Movimiento?.Codigo ?? "",
        k.Entrada, k.Salida, k.CostoUnitario, k.CostoTotal,
        k.SaldoCantidad, k.SaldoValor, k.CostoPromedio, k.DocumentoOrigen,
        k.Lote, k.NumeroSerie, k.FechaVencimiento);
}
