using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Application.Modules.Inventarios.Services;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Web.Authorization;

namespace RomaPro.Web.Areas.Inventarios.Controllers;

[Area("Inventarios")]
public class ArticulosController(
    IArticuloService articulos,
    IKardexService kardex,
    ICatalogoRepository<ArticuloCategoria> categorias,
    ICatalogoRepository<UnidadMedida> unidades,
    ICurrentUserService currentUser) : Controller
{
    [HasPermission(InventariosPermissions.ArticuloVer)]
    public async Task<IActionResult> Index(string? texto, int? categoriaId, bool? activo, int pagina = 1)
    {
        var resultado = await articulos.BuscarAsync(new ArticuloFiltro(texto, categoriaId, activo), pagina, 20);
        ViewBag.Filtro = (texto, categoriaId, activo);
        ViewBag.Categorias = new SelectList(await categorias.ListarAsync(), "Id", "Nombre");
        ViewBag.Activos = new SelectList(
            new List<object>
            {
                new { Id = true, Nombre = "Activo" },
                new { Id = false, Nombre = "Inactivo" }
            }, "Id", "Nombre");
        return View(resultado);
    }

    [HasPermission(InventariosPermissions.ArticuloVer)]
    public async Task<IActionResult> Detalle(Guid id)
    {
        var articulo = await articulos.ObtenerAsync(id);
        if (articulo is null) return NotFound();
        ViewBag.Stock = await kardex.StockPorBodegaAsync(null, 1, 500);
        return View(articulo);
    }

    /// <summary>Imagen servida con permiso server-side (anti-IDOR de archivos).</summary>
    [HasPermission(InventariosPermissions.ArticuloVer)]
    public async Task<IActionResult> Imagen(Guid id)
    {
        var imagen = await articulos.LeerImagenAsync(id);
        if (imagen is null) return NotFound();
        return File(imagen.Value.Contenido, imagen.Value.ContentType);
    }

    [HasPermission(InventariosPermissions.ArticuloCrear)]
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarFormularioAsync();
        ViewBag.CodigoSugerido = ""; // vacío = el servicio genera el correlativo ART-000N
        return View();
    }

    [HasPermission(InventariosPermissions.ArticuloCrear)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(ArticuloInput input, IFormFile? imagen)
    {
        var resultado = await articulos.CrearAsync(input, currentUser.UsuarioId!);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarFormularioAsync();
            return View(input);
        }
        if (imagen is { Length: > 0 })
        {
            await using var stream = imagen.OpenReadStream();
            await articulos.GuardarImagenAsync(resultado.Valor!.Id, imagen.FileName, stream, currentUser.UsuarioId!);
        }
        TempData["Ok"] = $"Artículo {resultado.Valor!.Codigo} registrado.";
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor.Id });
    }

    [HasPermission(InventariosPermissions.ArticuloEditar)]
    [HttpGet]
    public async Task<IActionResult> Editar(Guid id)
    {
        var articulo = await articulos.ObtenerAsync(id);
        if (articulo is null) return NotFound();
        await CargarFormularioAsync();
        return View(new ArticuloInput(articulo.Codigo, articulo.Nombre, articulo.CategoriaId,
            articulo.UnidadMedidaId, articulo.StockMinimo, articulo.PrecioReferencia));
    }

    [HasPermission(InventariosPermissions.ArticuloEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(Guid id, ArticuloInput input)
    {
        var resultado = await articulos.EditarAsync(id, input, currentUser.UsuarioId!);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error);
            await CargarFormularioAsync();
            return View(input);
        }
        TempData["Ok"] = "Artículo actualizado.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(InventariosPermissions.ArticuloEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(Guid id, bool activo)
    {
        var resultado = await articulos.CambiarEstadoAsync(id, activo, currentUser.UsuarioId!);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito
            ? "Estado actualizado." : resultado.Error;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(InventariosPermissions.ArticuloAnular)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(Guid id)
    {
        var resultado = await articulos.AnularAsync(id, currentUser.UsuarioId!);
        TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Artículo anulado." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HasPermission(InventariosPermissions.ArticuloEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarImagen(Guid id, IFormFile imagen)
    {
        if (imagen is { Length: > 0 })
        {
            await using var stream = imagen.OpenReadStream();
            var resultado = await articulos.GuardarImagenAsync(id, imagen.FileName, stream, currentUser.UsuarioId!);
            TempData[resultado.Exito ? "Ok" : "Error"] = resultado.Exito ? "Imagen actualizada." : resultado.Error;
        }
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HasPermission(InventariosPermissions.ArticuloEditar)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarImagen(Guid id)
    {
        await articulos.EliminarImagenAsync(id, currentUser.UsuarioId!);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task CargarFormularioAsync()
    {
        ViewBag.Categorias = new SelectList(await categorias.ListarAsync(), "Id", "Nombre");
        ViewBag.Unidades = new SelectList(await unidades.ListarAsync(), "Id", "Nombre");
    }
}
