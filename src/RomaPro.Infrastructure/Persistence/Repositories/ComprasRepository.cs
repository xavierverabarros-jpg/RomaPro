using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.Compras.Dtos;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class RequisicionRepository(AppDbContext db) : IRequisicionRepository
{
    public Task<Requisicion?> ObtenerConDetallesAsync(Guid id) =>
        db.Requisiciones
            .Include(r => r.Area)
            .Include(r => r.Asociado)
            .Include(r => r.Items.OrderBy(i => i.Orden))
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<(IReadOnlyList<Requisicion> Items, int Total)> BuscarAsync(RequisicionFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.Requisiciones.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(r => r.Codigo.Contains(t) || r.Justificacion.Contains(t) || r.SolicitantePor.Contains(t));
        }
        if (filtro.AsociadoId.HasValue) query = query.Where(r => r.AsociadoId == filtro.AsociadoId.Value);
        if (filtro.Estado.HasValue) query = query.Where(r => r.Estado == filtro.Estado.Value);
        if (filtro.AreaId.HasValue) query = query.Where(r => r.AreaId == filtro.AreaId.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(r => r.Area)
            .Include(r => r.Asociado)
            .OrderByDescending(r => r.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<(IReadOnlyList<Requisicion> Items, int Total)> BuscarPorSolicitanteAsync(string usuarioId, int pagina, int tamanoPagina)
    {
        var query = db.Requisiciones.Where(r => r.SolicitanteUsuarioId == usuarioId);
        var total = await query.CountAsync();
        var items = await query
            .Include(r => r.Area)
            .OrderByDescending(r => r.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Requisicion>> PendientesDeNivelAsync(int nivel)
    {
        // Cola del nivel: Pendiente con NivelActual==nivel, o ya aprobado el nivel previo
        var query = nivel switch
        {
            1 => db.Requisiciones.Where(r => r.Estado == EstadoRequisicion.Pendiente && r.NivelActual == 1),
            2 => db.Requisiciones.Where(r => (r.Estado == EstadoRequisicion.Pendiente && r.NivelActual == 2)
                                          || r.Estado == EstadoRequisicion.AprobadaPorNivel1),
            3 => db.Requisiciones.Where(r => (r.Estado == EstadoRequisicion.Pendiente && r.NivelActual == 3)
                                          || r.Estado == EstadoRequisicion.AprobadaPorNivel2),
            _ => db.Requisiciones.Where(r => false)
        };
        return await query
            .Include(r => r.Area)
            .Include(r => r.Items.OrderBy(i => i.Orden))
            .OrderBy(r => r.FechaRequerida)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Requisicion>> AprobadasSinOrdenAsync()
    {
        var conOrden = db.OrdenesCompra.Where(o => !o.Anulado).Select(o => o.RequisicionId);
        return await db.Requisiciones
            .Include(r => r.Area)
            .Where(r => r.Estado == EstadoRequisicion.Aprobada && !conOrden.Contains(r.Id))
            .OrderBy(r => r.FechaRequerida)
            .ToListAsync();
    }

    public Task<bool> TieneOrdenVivaAsync(Guid requisicionId) =>
        db.OrdenesCompra.AnyAsync(o => o.RequisicionId == requisicionId && !o.Anulado);

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.Requisiciones.OrderByDescending(r => r.Codigo).Select(r => r.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"REQ-{numero + 1:D4}";
    }
}

public class OrdenDeCompraRepository(AppDbContext db) : IOrdenDeCompraRepository
{
    public Task<OrdenDeCompra?> ObtenerConDetallesAsync(Guid id) =>
        db.OrdenesCompra
            .Include(o => o.Requisicion).ThenInclude(r => r!.Items.OrderBy(i => i.Orden))
            .Include(o => o.Asociado)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<(IReadOnlyList<OrdenDeCompra> Items, int Total)> BuscarAsync(OrdenFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.OrdenesCompra.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(o => o.Codigo.Contains(t) || o.Observaciones!.Contains(t));
        }
        if (filtro.AsociadoId.HasValue) query = query.Where(o => o.AsociadoId == filtro.AsociadoId.Value);
        if (filtro.Estado.HasValue) query = query.Where(o => o.Estado == filtro.Estado.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(o => o.Requisicion)
            .Include(o => o.Asociado)
            .OrderByDescending(o => o.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<bool> ExisteVivaPorRequisicionAsync(Guid requisicionId) =>
        db.OrdenesCompra.AnyAsync(o => o.RequisicionId == requisicionId && !o.Anulado);

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.OrdenesCompra.OrderByDescending(o => o.Codigo).Select(o => o.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 3 && int.TryParse(maximo[3..], out var n)) numero = n;
        return $"OC-{numero + 1:D4}";
    }

    public async Task<IReadOnlyList<OrdenDeCompra>> PorEstadoAsync(EstadoOrdenCompra? estado)
    {
        IQueryable<OrdenDeCompra> query = db.OrdenesCompra.Include(o => o.Asociado).Include(o => o.Requisicion);
        if (estado.HasValue) query = query.Where(o => o.Estado == estado.Value);
        return await query.OrderByDescending(o => o.FechaOrden).ToListAsync();
    }
}

public class CotizacionRepository(AppDbContext db) : ICotizacionRepository
{
    public Task<Cotizacion?> ObtenerConDetallesAsync(Guid id) =>
        db.Cotizaciones
            .Include(c => c.Requisicion)
            .Include(c => c.Asociado)
            .Include(c => c.Detalles).ThenInclude(d => d.RequisicionItem)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<IReadOnlyList<Cotizacion>> PorRequisicionAsync(Guid requisicionId) =>
        await db.Cotizaciones
            .Include(c => c.Requisicion)
            .Include(c => c.Asociado)
            .Include(c => c.Detalles).ThenInclude(d => d.RequisicionItem)
            .Where(c => c.RequisicionId == requisicionId)
            .OrderBy(c => c.Asociado.RazonSocial)
            .ToListAsync();

    public Task<bool> ExisteVivaAsync(Guid requisicionId, Guid asociadoId, Guid? excluyendoId = null) =>
        db.Cotizaciones.AnyAsync(c => c.RequisicionId == requisicionId && c.AsociadoId == asociadoId
            && !c.Anulado && (excluyendoId == null || c.Id != excluyendoId.Value));

    public async Task AgregarAsync(Cotizacion cotizacion) => await db.Cotizaciones.AddAsync(cotizacion);
}

public class RecepcionRepository(AppDbContext db) : IRecepcionRepository
{
    public Task<RecepcionOC?> ObtenerConDetallesAsync(Guid id) =>
        db.RecepcionesOC
            .Include(r => r.OrdenCompra)
            .Include(r => r.BodegaDestino)
            .Include(r => r.Lineas).ThenInclude(l => l.RequisicionItem)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<IReadOnlyList<RecepcionOC>> PorOrdenAsync(Guid ordenCompraId) =>
        await db.RecepcionesOC
            .Include(r => r.OrdenCompra)
            .Include(r => r.Lineas).ThenInclude(l => l.RequisicionItem)
            .Where(r => r.OrdenCompraId == ordenCompraId)
            .OrderByDescending(r => r.FechaRecepcion)
            .ToListAsync();

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.RecepcionesOC.OrderByDescending(r => r.Codigo).Select(r => r.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"REC-{numero + 1:D4}";
    }

    public async Task AgregarAsync(RecepcionOC recepcion) => await db.RecepcionesOC.AddAsync(recepcion);
}

public class FacturaRepository(AppDbContext db) : IFacturaRepository
{
    public Task<FacturaOC?> ObtenerConDetallesAsync(Guid id) =>
        db.FacturasOC
            .Include(f => f.OrdenCompra).ThenInclude(o => o.Asociado)
            .FirstOrDefaultAsync(f => f.Id == id);

    public async Task<(IReadOnlyList<FacturaOC> Items, int Total)> BuscarAsync(string? texto, string? estado, int pagina, int tamanoPagina)
    {
        var query = db.FacturasOC.Include(f => f.OrdenCompra).ThenInclude(o => o.Asociado).AsQueryable();
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            query = query.Where(f => f.Codigo.Contains(t) || f.NumeroFactura.Contains(t)
                || f.OrdenCompra.Codigo.Contains(t)
                || f.OrdenCompra.Asociado.RazonSocial.Contains(t));
        }
        if (!string.IsNullOrEmpty(estado) && Enum.TryParse<EstadoFacturaOC>(estado, out var e))
            query = query.Where(f => f.Estado == e);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(f => f.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<bool> ExisteNumeroAsync(Guid ordenCompraId, string numeroFactura, Guid? excluyendoId = null) =>
        db.FacturasOC.AnyAsync(f => f.OrdenCompraId == ordenCompraId
            && f.NumeroFactura == numeroFactura && !f.Anulado
            && (excluyendoId == null || f.Id != excluyendoId.Value));

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.FacturasOC.OrderByDescending(f => f.Codigo).Select(f => f.Codigo).FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"FAC-{numero + 1:D4}";
    }

    public async Task AgregarAsync(FacturaOC factura) => await db.FacturasOC.AddAsync(factura);
}
