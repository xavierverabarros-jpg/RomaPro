using Microsoft.EntityFrameworkCore;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Infrastructure.Persistence.Repositories;

public class EmpleadoRepository(AppDbContext db) : IEmpleadoRepository
{
    public async Task<(IReadOnlyList<Empleado> Items, int Total)> BuscarAsync(EmpleadoFiltro filtro, int pagina, int tamanoPagina)
    {
        var query = db.Empleados.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            query = query.Where(e =>
                e.Nombres.Contains(t) || e.Apellidos.Contains(t) ||
                e.Codigo.Contains(t) || e.DocumentoIdentidad.Contains(t));
        }
        if (filtro.AreaId.HasValue) query = query.Where(e => e.AreaId == filtro.AreaId.Value);
        if (filtro.CargoId.HasValue) query = query.Where(e => e.CargoId == filtro.CargoId.Value);
        if (filtro.Estado.HasValue) query = query.Where(e => e.Estado == filtro.Estado.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(e => e.Area)
            .Include(e => e.Cargo)
            .Include(e => e.Jefe)
            .OrderBy(e => e.Codigo)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public Task<Empleado?> ObtenerFichaAsync(Guid id) =>
        db.Empleados
            .Include(e => e.Area)
            .Include(e => e.Cargo)
            .Include(e => e.Jefe)
            .Include(e => e.Contratos).ThenInclude(c => c.TipoContrato)
            .Include(e => e.Documentos).ThenInclude(d => d.TipoDocumento)
            .Include(e => e.SolicitudesAusencia).ThenInclude(s => s.TipoAusencia)
            .FirstOrDefaultAsync(e => e.Id == id);

    public Task<Empleado?> ObtenerPorUsuarioAsync(string usuarioId) =>
        db.Empleados.FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

    public async Task<string> SiguienteCodigoAsync()
    {
        var maximo = await db.Empleados
            .OrderByDescending(e => e.Codigo)
            .Select(e => e.Codigo)
            .FirstOrDefaultAsync();
        var numero = 0;
        if (maximo != null && maximo.Length > 4 && int.TryParse(maximo[4..], out var n)) numero = n;
        return $"EMP-{numero + 1:D4}";
    }

    public async Task<IReadOnlyList<Empleado>> ObtenerEquipoAsync(Guid jefeId) =>
        await db.Empleados
            .Include(e => e.Area)
            .Include(e => e.Cargo)
            .Where(e => e.JefeId == jefeId)
            .OrderBy(e => e.Apellidos)
            .ToListAsync();

    public async Task<IReadOnlyList<Empleado>> PorContratoPorVencerAsync(int dias)
    {
        // Empleados con al menos un contrato Vigente por vencer/vencido
        var hoy = DateTime.Today;
        var limite = hoy.AddDays(dias);
        return await db.Empleados
            .Include(e => e.Contratos).ThenInclude(c => c.TipoContrato)
            .Where(e => e.Contratos.Any(c =>
                c.Estado == EstadoContrato.Vigente && c.FechaFin != null && c.FechaFin <= limite))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<(string UsuarioId, string Email)>> UsuariosSinEmpleadoAsync()
    {
        var vinculados = db.Empleados.Select(e => e.UsuarioId);
        var filas = await db.Users
            .Where(u => !vinculados.Contains(u.Id) && u.Activo)
            .Select(u => new { u.Id, u.Email })
            .ToListAsync();
        return filas.Select(f => (f.Id, f.Email ?? "")).ToList();
    }
}

public class DocumentoEmpleadoRepository(AppDbContext db) : IDocumentoEmpleadoRepository
{
    public async Task<IReadOnlyList<DocumentoEmpleado>> PorVencerAsync(int dias)
    {
        var limite = DateTime.Today.AddDays(dias);
        return await db.DocumentosEmpleado
            .Include(d => d.Empleado)
            .Include(d => d.TipoDocumento)
            .Where(d => d.FechaVencimiento != null && d.FechaVencimiento <= limite)
            .OrderBy(d => d.FechaVencimiento)
            .ToListAsync();
    }
}

public class SolicitudAusenciaRepository(AppDbContext db) : ISolicitudAusenciaRepository
{
    public Task<SolicitudAusencia?> ObtenerConDetallesAsync(Guid id) =>
        db.SolicitudesAusencia
            .Include(s => s.Empleado).ThenInclude(e => e!.Area)
            .Include(s => s.TipoAusencia)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<(IReadOnlyList<SolicitudAusencia> Items, int Total)> BuscarPorEmpleadoAsync(Guid empleadoId, int pagina, int tamanoPagina)
    {
        var query = db.SolicitudesAusencia
            .Include(s => s.TipoAusencia)
            .Where(s => s.EmpleadoId == empleadoId);
        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(s => s.FechaInicio)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<SolicitudAusencia>> PendientesDeJefaturaAsync(Guid jefeId) =>
        await db.SolicitudesAusencia
            .Include(s => s.Empleado).ThenInclude(e => e!.Area)
            .Include(s => s.TipoAusencia)
            .Where(s => s.Estado == EstadoSolicitudAusencia.Pendiente
                        && s.Empleado.JefeId == jefeId)
            .OrderBy(s => s.FechaInicio)
            .ToListAsync();

    public async Task<IReadOnlyList<SolicitudAusencia>> PendientesDeRrhhAsync() =>
        await db.SolicitudesAusencia
            .Include(s => s.Empleado).ThenInclude(e => e!.Area)
            .Include(s => s.TipoAusencia)
            .Where(s => s.Estado == EstadoSolicitudAusencia.AprobadaPorJefatura)
            .OrderBy(s => s.FechaInicio)
            .ToListAsync();

    public async Task<(IReadOnlyList<SolicitudAusencia> Items, int Total)> HistorialAsync(Guid? empleadoId, int pagina, int tamanoPagina)
    {
        var query = db.SolicitudesAusencia
            .Include(s => s.Empleado).ThenInclude(e => e!.Area)
            .Include(s => s.TipoAusencia);
        var filtrado = empleadoId.HasValue ? query.Where(s => s.EmpleadoId == empleadoId.Value) : query;
        var total = await filtrado.CountAsync();
        var items = await filtrado
            .OrderByDescending(s => s.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .ToListAsync();
        return (items, total);
    }

    public async Task<int> DiasVacacionesAprobadosEnAnoAsync(Guid empleadoId, int ano) =>
        await db.SolicitudesAusencia
            .Where(s => s.EmpleadoId == empleadoId
                        && s.Estado == EstadoSolicitudAusencia.Aprobada
                        && s.TipoAusencia.DescuentaVacaciones
                        && s.FechaInicio.Year == ano)
            .SumAsync(s => (int?)s.DiasCalendario) ?? 0;

    public async Task<int> DiasVacacionesEnTramiteAsync(Guid empleadoId, int ano) =>
        await db.SolicitudesAusencia
            .Where(s => s.EmpleadoId == empleadoId
                        && (s.Estado == EstadoSolicitudAusencia.Pendiente || s.Estado == EstadoSolicitudAusencia.AprobadaPorJefatura)
                        && s.TipoAusencia.DescuentaVacaciones
                        && s.FechaInicio.Year == ano)
            .SumAsync(s => (int?)s.DiasCalendario) ?? 0;

    public Task<bool> TieneSolapamientoAsync(Guid empleadoId, DateTime inicio, DateTime fin, Guid? excluirId) =>
        db.SolicitudesAusencia
            .AnyAsync(s => s.EmpleadoId == empleadoId
                           && (s.Estado == EstadoSolicitudAusencia.Pendiente
                               || s.Estado == EstadoSolicitudAusencia.AprobadaPorJefatura
                               || s.Estado == EstadoSolicitudAusencia.Aprobada)
                           && s.FechaInicio <= fin && s.FechaFin >= inicio
                           && (excluirId == null || s.Id != excluirId.Value));
}
