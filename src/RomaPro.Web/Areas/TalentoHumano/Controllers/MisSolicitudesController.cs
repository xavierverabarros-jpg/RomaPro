using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.TalentoHumano.Controllers;

/// <summary>
/// Autoservicio del empleado: IDOR-safe por diseño — el controlador NUNCA acepta
/// empleadoId; el servicio resuelve el empleado desde el usuario autenticado.
/// </summary>
[Area("TalentoHumano")]
public class MisSolicitudesController(
    ISolicitudAusenciaService solicitudes,
    ICatalogoRepository<TipoAusencia> tiposAusencia,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    public async Task<IActionResult> Index(int pagina = 1)
    {
        var resultado = await solicitudes.MisSolicitudesAsync(currentUser.UsuarioId!, pagina, 15);
        ViewBag.SinExpediente = resultado.TotalRegistros == 0 && pagina == 1 && !await TieneExpedienteAsync();
        return View(resultado);
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        ViewBag.TiposAusencia = await tiposAusencia.ListarAsync();
        return View();
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(SolicitudAusenciaInput input, bool enviarDirecto = true)
    {
        var resultado = await solicitudes.CrearAsync(currentUser.UsuarioId!, input, enviarDirecto);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            ViewBag.TiposAusencia = await tiposAusencia.ListarAsync();
            return View(input);
        }
        TempData["Ok"] = enviarDirecto
            ? $"Solicitud enviada ({resultado.Valor!.DiasCalendario} día(s)). Pendiente de aprobación de jefatura."
            : "Solicitud guardada como borrador.";
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        ViewBag.TiposAusencia = await tiposAusencia.ListarAsync();
        var resultado = await solicitudes.MisSolicitudesAsync(currentUser.UsuarioId!, 1, 100);
        var solicitud = resultado.Items.FirstOrDefault(s => s.Id == id);
        if (solicitud is null) return NotFound();
        if (solicitud.Estado != "Borrador")
        {
            TempData["Error"] = "Solo las solicitudes en Borrador pueden editarse.";
            return RedirectToAction(nameof(Index));
        }
        return View(new SolicitudAusenciaInput(solicitud.TipoAusenciaId, solicitud.FechaInicio, solicitud.FechaFin, solicitud.Motivo));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, SolicitudAusenciaInput input)
    {
        var resultado = await solicitudes.EditarAsync(id, currentUser.UsuarioId!, input);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            ViewBag.TiposAusencia = await tiposAusencia.ListarAsync();
            return View(input);
        }
        TempData["Ok"] = "Solicitud actualizada.";
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enviar(Guid id)
    {
        var resultado = await solicitudes.EnviarAsync(id, currentUser.UsuarioId!);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Solicitud enviada a aprobación." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(Guid id)
    {
        var resultado = await solicitudes.CancelarAsync(id, currentUser.UsuarioId!);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Solicitud cancelada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(TalentoHumanoPermissions.SaldoVer)]
    public async Task<IActionResult> MiSaldo()
    {
        var saldo = await solicitudes.CalcularMiSaldoAsync(currentUser.UsuarioId!);
        ViewBag.SinExpediente = saldo is null;
        return View(saldo);
    }

    private async Task<bool> TieneExpedienteAsync()
    {
        var ficha = await solicitudes.CalcularMiSaldoAsync(currentUser.UsuarioId!);
        return ficha is not null;
    }
}

