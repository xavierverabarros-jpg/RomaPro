using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Application.Modules.Compras.Interfaces;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Dtos;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using EstadoContrato = RomaPro.Domain.Entities.TalentoHumano.EstadoContrato;

namespace RomaPro.Application.Modules.Notificaciones.Services;

/// <summary>
/// Panel de alertas operativas en vivo (no requiere configuración): consolida
/// vencimientos y riesgos de todos los módulos. Cada categoría se incluye solo
/// si el usuario tiene el permiso Ver del módulo origen (defensa en profundidad:
/// el panel no revela datos de módulos a los que el usuario no accede).
/// </summary>
public class AlertasService(
    IDocumentoAsociadoRepository documentosAsociado,
    IEmpleadoRepository empleados,
    IDocumentoEmpleadoRepository documentosEmpleado,
    IArticuloRepository articulos,
    IMovimientoInventarioRepository movimientos,
    IPlanPreventivoRepository planes,
    IOrdenTrabajoRepository ordenesTrabajo,
    IRequisicionRepository requisiciones,
    IOficioRepository oficios,
    IPermissionChecker permisos,
    TimeProvider time) : IAlertasService
{
    public async Task<IReadOnlyList<AlertaOperativaDto>> ObtenerAlertasAsync(string usuarioId, int dias)
    {
        var hoy = time.GetUtcNow().UtcDateTime;
        var alertas = new List<AlertaOperativaDto>();

        // ── Asociados: documentos por vencer/vencidos ──────────────────────────
        if (await permisos.TienePermisoAsync(usuarioId, "Asociados.Documento.Ver"))
        {
            foreach (var d in await documentosAsociado.PorVencerAsync(dias))
            {
                var diasRestantes = d.FechaVencimiento.HasValue ? (d.FechaVencimiento.Value.Date - hoy.Date).Days : 0;
                alertas.Add(new AlertaOperativaDto("Asociados",
                    $"Documento de asociado: {d.TipoDocumento.Nombre}",
                    $"{d.Asociado.RazonSocial} — {d.NombreArchivo}",
                    d.FechaVencimiento, diasRestantes, d.EstaVencido(hoy),
                    $"/Asociados/Documentos?asociadoId={d.AsociadoId}"));
            }
        }

        // ── Talento Humano: contratos y documentos del expediente ─────────────
        if (await permisos.TienePermisoAsync(usuarioId, "TalentoHumano.Contrato.Ver"))
        {
            foreach (var c in await empleados.PorContratoPorVencerAsync(dias))
            {
                foreach (var contrato in c.Contratos.Where(c => c.Estado == EstadoContrato.Vigente
                             && c.FechaFin.HasValue && c.FechaFin.Value.Date <= hoy.Date.AddDays(dias)))
                {
                    var diasRestantes = (contrato.FechaFin!.Value.Date - hoy.Date).Days;
                    alertas.Add(new AlertaOperativaDto("Talento Humano",
                        $"Contrato {contrato.TipoContrato.Nombre} por vencer",
                        $"{c.NombreCompleto} ({c.Codigo})",
                        contrato.FechaFin, diasRestantes, diasRestantes < 0,
                        $"/TalentoHumano/Empleados/Detalle/{c.Id}"));
                }
            }
        }

        if (await permisos.TienePermisoAsync(usuarioId, "TalentoHumano.Documento.Ver"))
        {
            foreach (var d in await documentosEmpleado.PorVencerAsync(dias))
            {
                var diasRestantes = d.FechaVencimiento.HasValue ? (d.FechaVencimiento.Value.Date - hoy.Date).Days : 0;
                alertas.Add(new AlertaOperativaDto("Talento Humano",
                    $"Documento de empleado: {d.TipoDocumento.Nombre}",
                    $"{d.Empleado.NombreCompleto} — {d.NombreArchivo}",
                    d.FechaVencimiento, diasRestantes, d.EstaVencido(hoy),
                    $"/TalentoHumano/Empleados/Detalle/{d.EmpleadoId}"));
            }
        }

        // ── Inventarios: artículos bajo stock mínimo ──────────────────────────
        if (await permisos.TienePermisoAsync(usuarioId, "Inventarios.Articulo.Ver"))
        {
            var stock = await movimientos.StockPorBodegaAsync(null);
            var porArticulo = stock
                .GroupBy(s => new { s.ArticuloId, s.Codigo, s.Articulo })
                .Select(g => (g.Key.ArticuloId, g.Key.Codigo, g.Key.Articulo, Total: g.Sum(x => x.Stock)))
                .ToList();
            var articulosConMinimo = await articulos.ActivosAsync();
            var minimos = articulosConMinimo.Where(a => a.StockMinimo > 0)
                .ToDictionary(a => a.Id, a => (a.Codigo, a.Nombre, a.StockMinimo));

            foreach (var (articuloId, codigo, _nombre, total) in porArticulo)
            {
                if (!minimos.TryGetValue(articuloId, out var info)) continue;
                if (total <= info.StockMinimo)
                    alertas.Add(new AlertaOperativaDto("Inventarios",
                        $"Stock bajo mínimo: {info.Nombre}",
                        $"Stock total {total:0.##} ≤ mínimo {info.StockMinimo:0.##} ({codigo})",
                        null, 0, false, $"/Inventarios/Kardex?articuloId={articuloId}"));
            }
        }

        // ── Mantenimiento: planes preventivos a generar y OTs preventivas vencidas ──
        if (await permisos.TienePermisoAsync(usuarioId, "Mantenimiento.Plan.Ver"))
        {
            foreach (var p in await planes.VencidosAsync(hoy))
                alertas.Add(new AlertaOperativaDto("Mantenimiento",
                    $"Plan preventivo a generar: {p.Nombre}",
                    $"{p.Activo.Nombre} — venció el {p.ProximaGeneracion:dd/MM/yyyy}",
                    p.ProximaGeneracion, (p.ProximaGeneracion.Date - hoy.Date).Days, true,
                    "/Mantenimiento/Planes"));
        }

        if (await permisos.TienePermisoAsync(usuarioId, "Mantenimiento.Orden.Ver"))
        {
            var desde = hoy.Date.AddDays(-90);
            var enRango = await ordenesTrabajo.EnRangoAsync(desde, hoy);
            foreach (var ot in enRango.Where(o =>
                    o.Tipo == TipoOrdenTrabajo.Preventiva
                    && o.Estado is EstadoOrdenTrabajo.Abierta or EstadoOrdenTrabajo.EnProceso
                    && o.FechaProgramada.HasValue && o.FechaProgramada.Value.Date < hoy.Date))
            {
                var atraso = (hoy.Date - ot.FechaProgramada!.Value.Date).Days;
                alertas.Add(new AlertaOperativaDto("Mantenimiento",
                    $"OT preventiva atrasada: {ot.Titulo}",
                    $"{ot.Activo.Nombre} ({ot.Codigo}) — {atraso} día(s) de atraso",
                    ot.FechaProgramada, -atraso, true,
                    $"/Mantenimiento/OrdenesTrabajo/Ficha/{ot.Id}"));
            }
        }

        // ── Compras: requisiciones pendientes de aprobación (niveles 1-3) ──────
        if (await permisos.TienePermisoAsync(usuarioId, "Compras.Requisicion.AprobarNivel1")
            || await permisos.TienePermisoAsync(usuarioId, "Compras.Requisicion.AprobarNivel2")
            || await permisos.TienePermisoAsync(usuarioId, "Compras.Requisicion.AprobarNivel3"))
        {
            var pendientes = new List<Domain.Entities.Compras.Requisicion>();
            for (var nivel = 1; nivel <= 3; nivel++)
            {
                var codigo = nivel switch
                {
                    1 => "Compras.Requisicion.AprobarNivel1",
                    2 => "Compras.Requisicion.AprobarNivel2",
                    _ => "Compras.Requisicion.AprobarNivel3"
                };
                if (await permisos.TienePermisoAsync(usuarioId, codigo))
                    pendientes.AddRange(await requisiciones.PendientesDeNivelAsync(nivel));
            }
            foreach (var r in pendientes.DistinctBy(r => r.Id))
                alertas.Add(new AlertaOperativaDto("Compras",
                    $"Requisición pendiente de aprobación: {r.Codigo}",
                    $"{r.SolicitantePor} — {r.MontoTotal:N2}",
                    r.FechaRequerida, (r.FechaRequerida.Date - hoy.Date).Days,
                    r.FechaRequerida.Date < hoy.Date,
                    $"/Compras/Aprobaciones/Pendientes"));
        }

        // ── Oficios: pendientes de respuesta por vencer/vencidos ───────────────
        if (await permisos.TienePermisoAsync(usuarioId, "Oficios.Oficio.Ver"))
        {
            foreach (var o in await oficios.EmitidosConPlazoAsync())
            {
                if (o.PlazoRespuesta is null) continue;
                var diasRestantes = (o.PlazoRespuesta.Value.Date - hoy.Date).Days;
                if (diasRestantes > dias) continue; // fuera de la ventana solicitada
                alertas.Add(new AlertaOperativaDto("Oficios",
                    $"Respuesta de oficio {o.Codigo} por vencer",
                    $"{o.Asunto} — destinatario: {o.Destinatario}",
                    o.PlazoRespuesta, diasRestantes, diasRestantes < 0,
                    $"/Oficios/Oficios/Detalle/{o.Id}"));
            }
        }

        return alertas
            .OrderBy(a => a.Vencido ? 0 : 1)
            .ThenBy(a => a.DiasRestantes)
            .ToList();
    }

}
