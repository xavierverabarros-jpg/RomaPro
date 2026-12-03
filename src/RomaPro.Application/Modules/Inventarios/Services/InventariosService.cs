using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Inventarios.Dtos;
using RomaPro.Application.Modules.Inventarios.Interfaces;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Application.Modules.Inventarios.Services;

public class ArticuloService(
    IArticuloRepository articulos,
    IRepository<Articulo> repoBase,
    IFileStorage storage,
    IUnitOfWork uow,
    TimeProvider time) : IArticuloService
{
    public async Task<PagedResult<ArticuloDto>> BuscarAsync(ArticuloFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await articulos.BuscarAsync(filtro, pagina, tamanoPagina);
        var dtos = new List<ArticuloDto>();
        foreach (var a in items)
            dtos.Add(Mapear(a, await CalcularStockTotalAsync(a.Id)));
        return new PagedResult<ArticuloDto>
        {
            Items = dtos, TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<ArticuloDto?> ObtenerAsync(Guid id)
    {
        var a = await articulos.ObtenerFichaAsync(id);
        if (a is null) return null;
        return Mapear(a, await CalcularStockTotalAsync(a.Id));
    }

    public async Task<Result<ArticuloDto>> CrearAsync(ArticuloInput input, string usuarioId)
    {
        // SKU: si viene vacío se genera el correlativo auto (ART-000N); si viene, se valida unicidad
        if (string.IsNullOrWhiteSpace(input.Codigo))
            input = input with { Codigo = await articulos.SiguienteCodigoAsync() };

        var error = Validar(input);
        if (error != null) return Result<ArticuloDto>.Fallar(error);

        if (await articulos.ExisteCodigoAsync(input.Codigo.Trim()))
            return Result<ArticuloDto>.Fallar($"Ya existe un artículo con el código {input.Codigo.Trim()}.");

        var entidad = new Articulo
        {
            Codigo = input.Codigo.Trim(),
            Activo = true
        };
        Aplicar(entidad, input);
        await repoBase.AgregarAsync(entidad);
        await uow.GuardarCambiosAsync();
        var ficha = await articulos.ObtenerFichaAsync(entidad.Id);
        return Result<ArticuloDto>.Ok(Mapear(ficha!, await CalcularStockTotalAsync(entidad.Id)));
    }

    public async Task<Result<ArticuloDto>> EditarAsync(Guid id, ArticuloInput input, string usuarioId)
    {
        var entidad = await articulos.ObtenerFichaAsync(id);
        if (entidad is null) return Result<ArticuloDto>.Fallar("Artículo no encontrado.");

        if (entidad.Codigo != input.Codigo.Trim() && await articulos.ExisteCodigoAsync(input.Codigo.Trim(), id))
            return Result<ArticuloDto>.Fallar($"Ya existe otro artículo con el código {input.Codigo.Trim()}.");

        var error = Validar(input);
        if (error != null) return Result<ArticuloDto>.Fallar(error);

        entidad.Codigo = input.Codigo.Trim();
        Aplicar(entidad, input);
        await uow.GuardarCambiosAsync();
        var ficha = await articulos.ObtenerFichaAsync(id);
        return Result<ArticuloDto>.Ok(Mapear(ficha!, await CalcularStockTotalAsync(id)));
    }

    public async Task<Result> CambiarEstadoAsync(Guid id, bool activo, string usuarioId)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Artículo no encontrado.");
        entidad.CambiarEstado(activo);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid id, string usuarioId)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Artículo no encontrado.");
        entidad.Anulado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> GuardarImagenAsync(Guid id, string nombreArchivo, Stream contenido, string usuarioId)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Artículo no encontrado.");
        try
        {
            var ruta = await storage.GuardarAsync(id, nombreArchivo, contenido);
            if (entidad.ImagenRuta != null) storage.Eliminar(entidad.ImagenRuta);
            entidad.ImagenRuta = ruta;
            entidad.ImagenNombre = Path.GetFileName(nombreArchivo.Replace('\0', ' '));
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> EliminarImagenAsync(Guid id, string usuarioId)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Artículo no encontrado.");
        if (entidad.ImagenRuta is null) return Result.Fallar("El artículo no tiene imagen.");
        storage.Eliminar(entidad.ImagenRuta);
        entidad.ImagenRuta = null;
        entidad.ImagenNombre = null;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<(byte[] Contenido, string ContentType)?> LeerImagenAsync(Guid id)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad?.ImagenRuta is null) return null;
        return await storage.LeerAsync(entidad.ImagenRuta);
    }

    private static async Task<decimal> CalcularStockTotalAsync(Guid articuloId)
    {
        // El stock detallado se consulta vía KardexService.StockPorBodega; aquí 0 como placeholder del fichero.
        return await Task.FromResult(0m);
    }

    private static void Aplicar(Articulo entidad, ArticuloInput input)
    {
        entidad.Actualizar(input.Nombre, input.StockMinimo, input.PrecioReferencia);
        entidad.CategoriaId = input.CategoriaId;
        entidad.UnidadMedidaId = input.UnidadMedidaId;
    }

    private static string? Validar(ArticuloInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Codigo)) return "El código (SKU) es obligatorio.";
        if (input.Codigo.Trim().Length > 30) return "El código no puede exceder 30 caracteres.";
        if (string.IsNullOrWhiteSpace(input.Nombre)) return "El nombre es obligatorio.";
        if (input.StockMinimo < 0) return "El stock mínimo no puede ser negativo.";
        return null;
    }

    public static ArticuloDto Mapear(Articulo a, decimal stockActual) => new(
        a.Id, a.Codigo, a.Nombre, a.CategoriaId, a.Categoria?.Nombre ?? "",
        a.UnidadMedidaId, a.UnidadMedida?.Nombre ?? "", a.StockMinimo, a.PrecioReferencia,
        a.Activo, a.ImagenNombre, null, stockActual);
}
