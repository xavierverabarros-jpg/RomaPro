using Microsoft.AspNetCore.Mvc;
using RomaPro.Application.Modules.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.TalentoHumano.Controllers;

/// <summary>Alertas consolidadas del módulo: contratos y documentos por vencer.</summary>
[Area("TalentoHumano")]
public class AlertasController(IAlertaTalentoService alertas) : Controller
{
    [HasPermission(TalentoHumanoPermissions.ContratoVer)]
    public async Task<IActionResult> Index(int? dias)
    {
        ViewBag.Dias = dias;
        ViewBag.DiasUsados = dias ?? 30; // el servicio usa la config si es null
        return View(await alertas.ObtenerAlertasAsync(dias));
    }
}
