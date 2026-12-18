using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.Oficios;
using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.Oficios;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Oficios.Controllers;

/// <summary>
/// CRUD + flujo de estados del oficio. IDOR/CSRF estándar: antiforgery en cada POST,
/// el servidor valida el estado antes de cada transición (la entidad lanza si es inválida).
/// </summary>
[Area("Oficios")]
public class OficiosController(
    IOficioService oficios,
    IOficiosCatalogoService catalogos,
    IEmpleadoService empleados,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(OficiosPermissions.OficioVer)]
    public async Task<IActionResult> Index(string? texto, int? serieId, int? tipoId,
        DireccionOficio? direccion, EstadoOficio? estado, int pagina = 1)
    {
        var resultado = await oficios.BuscarAsync(
            new OficioFiltro(texto, serieId, tipoId, direccion, estado, null, null, null), pagina, 20);
        ViewBag.Filtro = (texto, serieId, tipoId, direccion, estado);
        await CargarSelectoresAsync();
        ViewBag.Direcciones = new SelectList(
            Enum.GetValues<DireccionOficio>().Select(d => new { Id = (int)d, Nombre = d.ToString() }),
            "Id", "Nombre");
        ViewBag.Estados = new SelectList(
            Enum.GetValues<EstadoOficio>().Select(e => new { Id = (int)e, Nombre = e.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(OficiosPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, int? serieId, int? tipoId,
        DireccionOficio? direccion, EstadoOficio? estado)
    {
        var bytes = await export.OficiosExcelAsync(
            new OficioFiltro(texto, serieId, tipoId, direccion, estado, null, null, null));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"oficios-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HasPermission(OficiosPermissions.OficioVer)]
    public async Task<IActionResult> Pendientes()
    {
        return View(await oficios.PendientesRespuestaAsync());
    }

    [HasPermission(OficiosPermissions.OficioVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var oficio = await oficios.ObtenerAsync(id);
        if (oficio is null) return NotFound();
        return View(oficio);
    }

    [HasPermission(OficiosPermissions.OficioCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarSelectoresAsync();
        return View();
    }

    [HasPermission(OficiosPermissions.OficioCrear)]
    /// <summary>Lee los participantes del form (remitentes_N.nombre/email, destinatarios_N.*).</summary>
    private static List<ParticipanteInput> LeerParticipantes(IFormCollection form, string prefijo)
    {
        var lista = new List<ParticipanteInput>();
        for (var i = 0; i < 50 && form.ContainsKey($"{prefijo}_{i}.nombre"); i++)
        {
            var nombre = form[$"{prefijo}_{i}.nombre"].ToString();
            if (!string.IsNullOrWhiteSpace(nombre))
                lista.Add(new ParticipanteInput(nombre, form[$"{prefijo}_{i}.email"].ToString()));
        }
        return lista;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(OficioInput input, IFormFile? archivo)
    {
        input = input with { Remitentes = LeerParticipantes(Request.Form, "remitentes"),
                             Destinatarios = LeerParticipantes(Request.Form, "destinatarios") };
        if (!ModelState.IsValid)
        {
            await CargarSelectoresAsync();
            return View(input);
        }
        var resultado = await oficios.CrearAsync(input, User.Identity?.Name ?? "");
        if (archivo is { Length: > 0 } && resultado.Exito)
        {
            await using var stream = archivo.OpenReadStream();
            var subida = await oficios.SubirDocumentoAsync(resultado.Valor!.Id, stream, archivo.FileName,
                User.Identity?.Name ?? "");
            if (!subida.Exito)
            {
                ModelState.AddModelError(string.Empty, subida.Error!);
                await CargarSelectoresAsync();
                return View(input);
            }
        }
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            return View(input);
        }
        TempData["Ok"] = $"Oficio {resultado.Valor!.Codigo} creado.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(OficiosPermissions.OficioEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var oficio = await oficios.ObtenerAsync(id);
        if (oficio is null) return NotFound();
        if (!oficio.EsEditable)
        {
            TempData["Error"] = "Solo los oficios en Elaboración pueden editarse.";
            return RedirectToAction(nameof(Detalle), new { id });
        }
        ViewBag.OficioId = id;
        ViewBag.OficioActual = oficio;
        await CargarSelectoresAsync();
        return View(new OficioInput(oficio.SerieId, oficio.TipoOficioId,
            Enum.Parse<DireccionOficio>(oficio.Direccion), oficio.Asunto, oficio.Destinatario,
            oficio.Dependencia, oficio.FechaOficio, oficio.RespondeAOficioId,
            oficio.ResponsableRespuestaId, oficio.PlazoRespuesta,
            oficio.Remitentes.Select(p => new ParticipanteInput(p.Nombre, p.Email)).ToList(),
            oficio.Destinatarios.Select(p => new ParticipanteInput(p.Nombre, p.Email)).ToList()));
    }

    [HasPermission(OficiosPermissions.OficioEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, OficioInput input, IFormFile? archivo)
    {
        input = input with { Remitentes = LeerParticipantes(Request.Form, "remitentes"),
                             Destinatarios = LeerParticipantes(Request.Form, "destinatarios") };
        if (!ModelState.IsValid)
        {
            ViewBag.OficioId = id;
            await CargarSelectoresAsync();
            return View(input);
        }
        var resultado = await oficios.EditarAsync(id, input,
            archivo is { Length: > 0 } ? archivo.OpenReadStream() : null, archivo?.FileName);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            ViewBag.OficioId = id;
            await CargarSelectoresAsync();
            return View(input);
        }
        TempData["Ok"] = "Oficio actualizado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    // ── Repositorio documental ──────────────────────────────────────────────

    [HasPermission(OficiosPermissions.OficioEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirDocumento(Guid id, IFormFile? archivo)
    {
        if (archivo is not { Length: > 0 })
        {
            TempData["Error"] = "Selecciona un PDF.";
            return RedirectToAction(nameof(Detalle), new { id });
        }
        await using var stream = archivo.OpenReadStream();
        var resultado = await oficios.SubirDocumentoAsync(id, stream, archivo.FileName, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Documento subido al repositorio."
            : resultado.Error!;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetirarDocumento(Guid id, Guid documentoId)
    {
        var resultado = await oficios.RetirarDocumentoAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Documento retirado (queda en el histórico del repositorio)."
            : resultado.Error!;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioVer)]
    [HttpGet]
    public async Task<IActionResult> DescargarDocumento(Guid id, Guid documentoId)
    {
        var resultado = await oficios.DescargarDocumentoAsync(id, documentoId);
        if (!resultado.Exito) return NotFound();
        return File(resultado.Valor!.Contenido, "application/pdf", resultado.Valor.NombreOriginal);
    }

    /// <summary>Sirve el documento inline (Content-Disposition: attachment no) para el preview embebido.</summary>
    [HasPermission(OficiosPermissions.OficioVer)]
    [HttpGet]
    public async Task<IActionResult> VerDocumento(Guid id, Guid documentoId)
    {
        var resultado = await oficios.DescargarDocumentoAsync(id, documentoId, registrarBitacora: false);
        if (!resultado.Exito) return NotFound();
        return File(resultado.Valor!.Contenido, "application/pdf");
    }

    [HasPermission(OficiosPermissions.OficioVer)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerificarIntegridad(Guid id, Guid documentoId)
    {
        var resultado = await oficios.VerificarIntegridadAsync(id, documentoId);
        if (!resultado.Exito)
        {
            TempData["Error"] = resultado.Error;
        }
        else if (resultado.Valor!.Integro)
        {
            TempData["Ok"] = $"Integridad verificada: el SHA-256 del archivo coincide ({resultado.Valor.HashActual[..16]}…).";
        }
        else
        {
            TempData["Error"] = $"¡Fallo de integridad! El hash del archivo ({resultado.Valor.HashActual[..16]}…) no coincide con el registrado.";
        }
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioVer)]
    [HttpGet]
    public async Task<IActionResult> DescargarAdjunto(Guid id)
    {
        var adjunto = await oficios.DescargarAdjuntoAsync(id);
        if (adjunto is null) return NotFound();
        return File(adjunto.Value.Contenido, adjunto.Value.ContentType, adjunto.Value.NombreArchivo);
    }

    // ── flujo de estados ────────────────────────────────────────────────────

    [HasPermission(OficiosPermissions.OficioEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarARevision(Guid id)
    {
        var resultado = await oficios.EnviarARevisionAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Oficio enviado a revisión." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioRevisar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AprobarRevision(Guid id, string? observaciones)
    {
        var resultado = await oficios.AprobarRevisionAsync(id, User.Identity?.Name ?? "", observaciones);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Revisión aprobada; listo para firma." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioRevisar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Devolver(Guid id, string observaciones)
    {
        var resultado = await oficios.DevolverAsync(id, User.Identity?.Name ?? "", observaciones);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Oficio devuelto para corrección." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioFirmar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Firmar(Guid id)
    {
        var resultado = await oficios.FirmarAsync(id, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Oficio firmado y emitido." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioResponder)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarRespuesta(Guid id, string resumen)
    {
        var resultado = await oficios.RegistrarRespuestaAsync(id, resumen, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Respuesta registrada; oficio archivado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(OficiosPermissions.OficioAnular)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id, string motivo)
    {
        var resultado = await oficios.AnularAsync(id, motivo, User.Identity?.Name ?? "");
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Oficio anulado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task CargarSelectoresAsync()
    {
        ViewBag.Series = new SelectList(await catalogos.SeriesAsync(), "Id", "Nombre");
        ViewBag.Tipos = new SelectList(await catalogos.TiposAsync(), "Id", "Nombre");

        // Empleados activos para "responsable de respuesta"
        var equipo = await empleados.BuscarAsync(
            new RomaPro.Application.Modules.TalentoHumano.Dtos.EmpleadoFiltro(null, null, null,
                RomaPro.Domain.Entities.TalentoHumano.EstadoEmpleado.Activo), 1, 500);
        ViewBag.Empleados = new SelectList(equipo.Items.Select(e => new { Id = e.Id, Nombre = $"{e.Codigo} — {e.NombreCompleto}" }), "Id", "Nombre");

        // Oficios Emitidos vivos para "responde a" (referencia cruzada) — como SelectListItem para asp-items
        ViewBag.OficiosReferencia = new SelectList(
            (await oficios.PendientesRespuestaAsync())
                .Select(o => new { o.Id, Nombre = $"{o.Codigo} — {o.Asunto}" }),
            "Id", "Nombre");
    }
}
