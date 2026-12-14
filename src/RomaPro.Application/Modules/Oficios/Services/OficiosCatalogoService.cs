using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Application.Modules.Oficios.Services;

/// <summary>Series de numeración y tipos de oficio (catálogos administables).</summary>
public class OficiosCatalogoService(
    IOficiosCatalogoRepository catalogos,
    IUnitOfWork uow) : IOficiosCatalogoService
{
    public async Task<IReadOnlyList<SerieDto>> SeriesAsync()
    {
        var lista = await catalogos.ListarSeriesAsync();
        return lista.Select(s => new SerieDto(s.Id, s.Nombre, s.Prefijo, s.UltimoNumero)).ToList();
    }

    public async Task<IReadOnlyList<TipoOficioDto>> TiposAsync()
    {
        var lista = await catalogos.ListarTiposAsync();
        return lista.Select(t => new TipoOficioDto(t.Id, t.Nombre)).ToList();
    }

    public async Task<Result<SerieDto>> CrearSerieAsync(string nombre, string prefijo, string usuarioNombre)
    {
        var error = ValidarSerie(nombre, prefijo);
        if (error != null) return Result<SerieDto>.Fallar(error);
        if (await catalogos.ExisteSerieAsync(nombre.Trim(), null))
            return Result<SerieDto>.Fallar("Ya existe una serie con ese nombre.");

        var serie = new SerieOficio
        {
            Nombre = nombre.Trim(),
            Prefijo = NormalizarPrefijo(prefijo)
        };
        await catalogos.AgregarSerieAsync(serie);
        await uow.GuardarCambiosAsync();
        return Result<SerieDto>.Ok(new SerieDto(serie.Id, serie.Nombre, serie.Prefijo, serie.UltimoNumero));
    }

    public async Task<Result> EditarSerieAsync(int id, string nombre, string prefijo, string usuarioNombre)
    {
        var serie = await catalogos.ObtenerSerieAsync(id);
        if (serie is null) return Result.Fallar("Serie no encontrada.");
        var error = ValidarSerie(nombre, prefijo);
        if (error != null) return Result.Fallar(error);
        if (await catalogos.ExisteSerieAsync(nombre.Trim(), id))
            return Result.Fallar("Ya existe una serie con ese nombre.");

        serie.Nombre = nombre.Trim();
        serie.Prefijo = NormalizarPrefijo(prefijo);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result<TipoOficioDto>> CrearTipoAsync(string nombre, string usuarioNombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            return Result<TipoOficioDto>.Fallar("El nombre del tipo es obligatorio (máx 100 caracteres).");
        if (await catalogos.ExisteTipoAsync(nombre.Trim(), null))
            return Result<TipoOficioDto>.Fallar("Ya existe un tipo con ese nombre.");

        var tipo = new TipoOficio { Nombre = nombre.Trim() };
        await catalogos.AgregarTipoAsync(tipo);
        await uow.GuardarCambiosAsync();
        return Result<TipoOficioDto>.Ok(new TipoOficioDto(tipo.Id, tipo.Nombre));
    }

    public async Task<Result> AnularCatalogoAsync(bool esSerie, int id, string usuarioNombre)
    {
        if (esSerie)
        {
            var serie = await catalogos.ObtenerSerieAsync(id);
            if (serie is null) return Result.Fallar("Serie no encontrada.");
            if (await catalogos.SerieTieneOficiosAsync(id))
                return Result.Fallar("La serie tiene oficios asociados y no puede anularse.");
            catalogos.AnularSerie(serie);
        }
        else
        {
            var tipo = await catalogos.ObtenerTipoAsync(id);
            if (tipo is null) return Result.Fallar("Tipo no encontrado.");
            if (await catalogos.TipoTieneOficiosAsync(id))
                return Result.Fallar("El tipo tiene oficios asociados y no puede anularse.");
            catalogos.AnularTipo(tipo);
        }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    private static string? ValidarSerie(string nombre, string prefijo)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            return "El nombre de la serie es obligatorio (máx 100 caracteres).";
        if (string.IsNullOrWhiteSpace(prefijo) || prefijo.Trim().Length > 15)
            return "El prefijo es obligatorio (máx 15 caracteres).";
        if (!System.Text.RegularExpressions.Regex.IsMatch(prefijo.Trim(), @"^[A-Za-z0-9\-]+$"))
            return "El prefijo solo admite letras, números y guiones.";
        return null;
    }

    private static string NormalizarPrefijo(string prefijo) => prefijo.Trim().ToUpperInvariant();
}
