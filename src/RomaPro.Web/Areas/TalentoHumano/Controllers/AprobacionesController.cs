using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Common.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Modules.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.TalentoHumano.Controllers;

/// <summary>
/// Flujo de aprobación: jefatura (paso 1, solo su equipo — el servicio valida JefeId)
/// y RRHH (paso 2, control definitivo).
/// </summary>
[Area("TalentoHumano")]
public class AprobacionesController(
    ISolicitudAusenciaService solicitudes,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(TalentoHumanoPermissions.AusenciaAprobar)]
    public async Task<IActionResult> PendientesJefatura()
    {
        var pendientes = await solicitudes.PendientesDeMiEquipoAsync(currentUser.UsuarioId!);
        return View(pendientes);
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaAprobar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AprobarJefatura(Guid id, string? observaciones)
    {
        var resultado = await solicitudes.AprobarComoJefaturaAsync(id, currentUser.UsuarioId!, observaciones);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Solicitud aprobada; pasa a control de RRHH." : resultado.Error;
        return RedirectToAction(nameof(PendientesJefatura));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaAprobar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RechazarJefatura(Guid id, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            TempData["Error"] = "El motivo del rechazo es obligatorio.";
            return RedirectToAction(nameof(PendientesJefatura));
        }
        var resultado = await solicitudes.RechazarComoJefaturaAsync(id, currentUser.UsuarioId!, motivo);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Solicitud rechazada." : resultado.Error;
        return RedirectToAction(nameof(PendientesJefatura));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaControlar)]
    public async Task<IActionResult> ControlRrhh()
    {
        var pendientes = await solicitudes.PendientesRrhhAsync();
        return View(pendientes);
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaControlar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AprobarRrhh(Guid id)
    {
        var resultado = await solicitudes.AprobarComoRrhhAsync(id, currentUser.UsuarioId!);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Solicitud aprobada definitivamente." : resultado.Error;
        return RedirectToAction(nameof(ControlRrhh));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaControlar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RechazarRrhh(Guid id, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            TempData["Error"] = "El motivo del rechazo es obligatorio.";
            return RedirectToAction(nameof(ControlRrhh));
        }
        var resultado = await solicitudes.RechazarComoRrhhAsync(id, currentUser.UsuarioId!, motivo);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Solicitud rechazada." : resultado.Error;
        return RedirectToAction(nameof(ControlRrhh));
    }

    [HasPermission(TalentoHumanoPermissions.AusenciaVer)]
    public async Task<IActionResult> Historial(Guid? empleadoId, int pagina = 1)
    {
        var resultado = await solicitudes.HistorialAsync(empleadoId, pagina, 30);
        ViewBag.EmpleadoId = empleadoId;
        return View(resultado);
    }
}
