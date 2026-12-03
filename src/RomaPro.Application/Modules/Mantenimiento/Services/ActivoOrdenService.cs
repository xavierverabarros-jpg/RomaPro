using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Application.Modules.Mantenimiento.Dtos;
using RomaPro.Application.Modules.Mantenimiento.Interfaces;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.Mantenimiento.Services;

public class ActivoService(
    IActivoRepository activos,
    IRepository<Activo> repoBase,
    ICatalogoRepository<CategoriaActivo> categorias,
    IUnitOfWork uow,
    TimeProvider time) : IActivoService
{
    public async Task<PagedResult<ActivoDto>> BuscarAsync(ActivoFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await activos.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<ActivoDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<ActivoDto?> ObtenerAsync(Guid id)
    {
        var a = await activos.ObtenerFichaAsync(id);
        return a is null ? null : Mapear(a);
    }

    public async Task<Result<ActivoDto>> CrearAsync(ActivoInput input, string usuarioId)
    {
        var error = Validar(input);
        if (error != null) return Result<ActivoDto>.Fallar(error);

        if (!string.IsNullOrWhiteSpace(input.NumeroSerie) && false) { } // número de serie no es único por diseño

        var entidad = new Activo
        {
            Codigo = await activos.SiguienteCodigoAsync(),
            VisibleEnCatalogo = true,
            Estado = EstadoActivo.Operativo
        };
        Aplicar(entidad, input);
        await repoBase.AgregarAsync(entidad);
        await uow.GuardarCambiosAsync();
        var ficha = await activos.ObtenerFichaAsync(entidad.Id);
        return Result<ActivoDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result<ActivoDto>> EditarAsync(Guid id, ActivoInput input, string usuarioId)
    {
        var entidad = await activos.ObtenerFichaAsync(id);
        if (entidad is null) return Result<ActivoDto>.Fallar("Activo no encontrado.");
        var error = Validar(input);
        if (error != null) return Result<ActivoDto>.Fallar(error);
        Aplicar(entidad, input);
        await uow.GuardarCambiosAsync();
        var ficha = await activos.ObtenerFichaAsync(id);
        return Result<ActivoDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> AnularAsync(Guid id, string usuarioId)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Activo no encontrado.");
        if (await activos.TieneOrdenesVivasAsync(id))
            return Result.Fallar("El activo tiene órdenes de trabajo vivas (Abiertas o EnProceso); canálcelas primero.");
        entidad.Anulado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CambiarEstadoAsync(Guid id, EstadoActivo nuevo, string usuarioId)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Activo no encontrado.");
        try
        {
            entidad.CambiarEstado(nuevo);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    private static void Aplicar(Activo entidad, ActivoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre))
            throw new InvalidOperationException("El nombre del activo es obligatorio.");
        entidad.Nombre = input.Nombre.Trim();
        entidad.CategoriaId = input.CategoriaId;
        entidad.UbicacionFisica = input.UbicacionFisica.Trim();
        entidad.Criticidad = input.Criticidad;
        entidad.FechaCompra = input.FechaCompra;
        entidad.CostoCompra = input.CostoCompra;
        entidad.Fabricante = input.Fabricante?.Trim();
        entidad.Modelo = input.Modelo?.Trim();
        entidad.NumeroSerie = input.NumeroSerie?.Trim();
        entidad.ResponsableEmpleadoId = input.ResponsableEmpleadoId;
        entidad.Notas = input.Notas?.Trim();
    }

    private static string? Validar(ActivoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre)) return "El nombre del activo es obligatorio.";
        if (input.Nombre.Trim().Length > 200) return "El nombre no puede exceder 200 caracteres.";
        if (string.IsNullOrWhiteSpace(input.UbicacionFisica)) return "La ubicación física es obligatoria.";
        if (input.CostoCompra.HasValue && input.CostoCompra.Value < 0) return "El costo de compra no puede ser negativo.";
        return null;
    }

    public static ActivoDto Mapear(Activo a) => new(
        a.Id, a.Codigo, a.Nombre, a.CategoriaId, a.Categoria?.Nombre ?? "",
        a.UbicacionFisica, a.Criticidad.ToString(), a.Estado.ToString(),
        a.FechaCompra, a.CostoCompra, a.Fabricante, a.Modelo, a.NumeroSerie,
        a.ResponsableEmpleadoId, a.Responsable?.NombreCompleto, a.Notas, a.VisibleEnCatalogo,
        a.OrdenesTrabajo.Count(o => !o.Anulado && o.Estado is EstadoOrdenTrabajo.Abierta or EstadoOrdenTrabajo.EnProceso));
}
