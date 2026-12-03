using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class ArticuloRepository(AppDbContext db) : IArticuloRepository
{
    public Task<Articulo?> ObtenerFichaAsync(Guid id) =>
        db.Articulos
            .Include(a => a.Categoria)
            .Include(a => a.UnidadMedida)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<(IReadOnlyList<Articulo> Items, int Total)> BuscarAsync(ArticuloFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.Articulos.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(a => a.Codigo.Contains(t) || a.Nombre.Contains(t));
        }
        if (filtro.CategoriaId.HasValue) query = query.Where(a => a.CategoriaId == filtro.CategoriaId.Value);
        if (filtro.Activo.HasValue) query = query.Where(a => a.Activo == filtro.Activo.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(a => a.Categoria)
            .Include(a => a.UnidadMedida)
            .OrderBy(a => a.Codigo)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<bool> ExisteCodigoAsync(string codigo, Guid? excluyendoId = null) =>
        db.Articulos.AnyAsync(a => a.Codigo == codigo && (excluyendoId == null || a.Id != excluyendoId.Value));

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.Articulos.OrderByDescending(a => a.Codigo).Select(a => a.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"ART-{numero + 1:D4}";
    }

    public async Task<IReadOnlyList<Articulo>> ActivosAsync() =>
        await db.Articulos.Where(a => a.Activo).OrderBy(a => a.Nombre).ToListAsync();
}

public class BodegaRepository(AppDbContext db) : IBodegaRepository
{
    public Task<Bodega?> ObtenerConUbicacionesAsync(Guid id) =>
        db.Bodegas
            .Include(b => b.Ubicaciones.OrderBy(u => u.Codigo))
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<(IReadOnlyList<Bodega> Items, int Total)> BuscarAsync(int pagina, int tamanoPagina)
    {
        var query = db.Bodegas.Include(b => b.Ubicaciones).AsQueryable();
        var total = await query.CountAsync();
        var items = await query
            .OrderBy(b => b.Nombre)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<bool> ExisteNombreAsync(string nombre, Guid? excluyendoId = null) =>
        db.Bodegas.AnyAsync(b => b.Nombre == nombre && (excluyendoId == null || b.Id != excluyendoId.Value));

    public Task<Bodega?> PrincipalAsync() =>
        db.Bodegas.FirstOrDefaultAsync(b => b.EsPrincipal && !b.Anulado);

    public async Task<IReadOnlyList<Bodega>> ActivasAsync() =>
        await db.Bodegas.Where(b => !b.Anulado).OrderBy(b => b.Nombre).ToListAsync();
}

public class MovimientoInventarioRepository(AppDbContext db) : IMovimientoInventarioRepository
{
    public async Task<(IReadOnlyList<MovimientoInventario> Items, int Total)> BuscarAsync(MovimientoFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.MovimientosInventario.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(m => m.Codigo.Contains(t) || m.DocumentoOrigen!.Contains(t) || m.Observaciones!.Contains(t));
        }
        if (filtro.ArticuloId.HasValue) query = query.Where(m => m.ArticuloId == filtro.ArticuloId.Value);
        if (filtro.BodegaId.HasValue) query = query.Where(m => m.BodegaId == filtro.BodegaId.Value);
        if (filtro.Tipo.HasValue) query = query.Where(m => m.Tipo == filtro.Tipo.Value);
        if (filtro.Desde.HasValue) query = query.Where(m => m.Fecha >= filtro.Desde.Value);
        if (filtro.Hasta.HasValue) query = query.Where(m => m.Fecha <= filtro.Hasta.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(m => m.Articulo)
            .Include(m => m.Bodega)
            .Include(m => m.BodegaDestino)
            .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Codigo)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.MovimientosInventario.OrderByDescending(m => m.Codigo).Select(m => m.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"MOV-{numero + 1:D4}";
    }

    /// <summary>Última línea del kardex por (artículo, bodega) — orden por Fecha y luego Id para desempate estable.</summary>
    public async Task<KardexLinea?> UltimaLineaAsync(Guid articuloId, Guid bodegaId) =>
        await db.KardexLineas
            .Where(k => k.ArticuloId == articuloId && k.BodegaId == bodegaId && !k.Anulado)
            .OrderByDescending(k => k.Fecha).ThenByDescending(k => k.Id)
            .FirstOrDefaultAsync();

    public async Task<decimal> StockAsync(Guid articuloId, Guid bodegaId) =>
        await db.KardexLineas
            .Where(k => k.ArticuloId == articuloId && k.BodegaId == bodegaId && !k.Anulado)
            .SumAsync(k => (decimal?)(k.Entrada - k.Salida)) ?? 0m;

    public Task<bool> ExisteMovimientoPorOrdenAsync(Guid ordenCompraId) =>
        db.MovimientosInventario.AnyAsync(m => m.OrdenCompraId == ordenCompraId && !m.Anulado);

    public Task<bool> ExisteMovimientoPorOrdenTrabajoAsync(Guid ordenTrabajoId) =>
        db.MovimientosInventario.AnyAsync(m => m.OrdenTrabajoId == ordenTrabajoId && !m.Anulado);

    public async Task<decimal> CostoConsumidoPorOrdenTrabajoAsync(Guid ordenTrabajoId)
    {
        var movIds = db.MovimientosInventario
            .Where(m => m.OrdenTrabajoId == ordenTrabajoId && !m.Anulado)
            .Select(m => m.Id);
        return await db.KardexLineas
            .Where(k => movIds.Contains(k.MovimientoId))
            .SumAsync(k => (decimal?)k.CostoTotal) ?? 0m;
    }

    public async Task AgregarDirectoAsync(MovimientoInventario movimiento, KardexLinea linea)
    {
        await db.MovimientosInventario.AddAsync(movimiento);
        await db.KardexLineas.AddAsync(linea);
    }

    public async Task<(IReadOnlyList<KardexLinea> Lineas, int Total)> KardexAsync(Guid articuloId, Guid? bodegaId, DateTime? desde, DateTime? hasta, int pagina, int tamanoPagina)
    {
        var query = db.KardexLineas
            .Include(k => k.Movimiento)
            .Where(k => k.ArticuloId == articuloId && !k.Anulado);
        if (bodegaId.HasValue) query = query.Where(k => k.BodegaId == bodegaId.Value);
        if (desde.HasValue) query = query.Where(k => k.Fecha >= desde.Value);
        if (hasta.HasValue) query = query.Where(k => k.Fecha <= hasta.Value);

        var total = await query.CountAsync();
        var lineas = await query
            .OrderBy(k => k.Fecha).ThenBy(k => k.Id)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (lineas, total);
    }

    public async Task<IReadOnlyList<StockFilaDto>> StockPorBodegaAsync(Guid? bodegaId)
    {
        var filas = await db.KardexLineas
            .Where(k => !k.Anulado && (bodegaId == null || k.BodegaId == bodegaId.Value))
            .GroupBy(k => new { k.ArticuloId, k.BodegaId })
            .Select(g => new
            {
                ArticuloId = g.Key.ArticuloId,
                BodegaId = g.Key.BodegaId,
                Stock = g.Sum(x => x.Entrada - x.Salida),
                UltimaFecha = g.Max(x => x.Fecha)
            })
            .ToListAsync();

        if (filas.Count == 0) return Array.Empty<StockFilaDto>();

        // CPP y datos del artículo: de la última línea de cada grupo
        var resultado = new List<StockFilaDto>();
        var articuloIds = filas.Select(f => f.ArticuloId).Distinct().ToList();
        var articulos = await db.Articulos
            .Include(a => a.UnidadMedida)
            .Where(a => articuloIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id);

        var bodegaIds = filas.Where(f => f.Stock != 0).Select(f => f.BodegaId).Distinct().ToList();
        var bodegas = await db.Bodegas
            .Where(b => bodegaIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id);

        foreach (var f in filas.Where(f => f.Stock != 0))
        {
            var ultima = await UltimaLineaAsync(f.ArticuloId, f.BodegaId);
            if (ultima is null) continue;
            articulos.TryGetValue(f.ArticuloId, out var articulo);
            bodegas.TryGetValue(f.BodegaId, out var bodega);
            resultado.Add(new StockFilaDto(
                f.ArticuloId,
                articulo?.Codigo ?? "",
                articulo?.Nombre ?? "",
                articulo?.UnidadMedida.Nombre ?? "",
                f.BodegaId,
                bodega?.Nombre ?? "",
                f.Stock,
                ultima.CostoPromedio,
                Math.Round(f.Stock * ultima.CostoPromedio, 2)));
        }
        return resultado.OrderBy(s => s.Codigo).ThenBy(s => s.Bodega).ToList();
    }
}
