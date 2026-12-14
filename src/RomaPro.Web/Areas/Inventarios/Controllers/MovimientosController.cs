using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Inventarios.Controllers;

[Area("Inventarios")]
public class MovimientosController(
    IMovimientoInventarioService movimientos,
    IArticuloService articulos,
    IBodegaService bodegas,
    IKardexService kardex,
    RomaPro.Infrastructure.Export.IExportService export) : Controller
{
    [HasPermission(InventariosPermissions.MovimientoVer)]
    public async Task<IActionResult> Index(string? texto, Guid? articuloId, Guid? bodegaId,
        TipoMovimientoInventario? tipo, int pagina = 1)
    {
        var resultado = await movimientos.BuscarAsync(
            new MovimientoFiltro(texto, articuloId, bodegaId, tipo, null, null), pagina, 20);
        ViewBag.Filtro = (texto, articuloId, bodegaId, tipo);
        await CargarSelectoresAsync();
        ViewBag.Tipos = new SelectList(
            Enum.GetValues<TipoMovimientoInventario>().Select(t => new { Id = (int)t, Nombre = t.ToString() }),
            "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(InventariosPermissions.MovimientoRegistrar)]
    [HttpGet]
    public async Task<IActionResult> Registrar()
    {
        await CargarSelectoresAsync();
        return View();
    }

    [HasPermission(InventariosPermissions.MovimientoRegistrar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(MovimientoInput input)
    {
        var resultado = await movimientos.RegistrarAsync(input, User.Identity?.Name ?? "");
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarSelectoresAsync();
            return View(input);
        }
        TempData["Ok"] = $"Movimiento {resultado.Valor!.Codigo} registrado ({resultado.Valor.Tipo}).";
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(InventariosPermissions.Exportar)]
    public async Task<IActionResult> ExportarExcel(string? texto, Guid? articuloId, Guid? bodegaId,
        TipoMovimientoInventario? tipo)
    {
        var bytes = await export.MovimientosExcelAsync(new MovimientoFiltro(texto, articuloId, bodegaId, tipo, null, null));
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"movimientos-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private async Task CargarSelectoresAsync()
    {
        // Entidades: la vista Registrar itera y arma select propios (con flags condicionales)
        ViewBag.Articulos = await articulos.BuscarAsync(new ArticuloFiltro(null, null, true), 1, 500).ContinueWith(t => t.Result.Items);
        ViewBag.Bodegas = await bodegas.BuscarAsync(1, 100).ContinueWith(t => t.Result.Items);
    }
}
