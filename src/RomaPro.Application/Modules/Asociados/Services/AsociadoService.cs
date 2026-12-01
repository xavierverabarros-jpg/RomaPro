using System.Linq;
using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Services;

public class AsociadoService(
    IAsociadoRepository asociados,
    IRepository<Asociado> repoBase,
    ICatalogoRepository<TipoAsociado> tiposAsociado,
    IUnitOfWork uow,
    TimeProvider time) : IAsociadoService
{
    public async Task<PagedResult<AsociadoDto>> BuscarAsync(AsociadoFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await asociados.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<AsociadoDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<AsociadoDto?> ObtenerAsync(Guid id)
    {
        var entidad = await asociados.ObtenerFichaAsync(id);
        return entidad is null ? null : Mapear(entidad);
    }

    public async Task<Result<AsociadoDto>> CrearAsync(AsociadoInput input)
    {
        var validacion = ValidarInput(input);
        if (validacion != null) return Result<AsociadoDto>.Fallar(validacion);

        // Identificación fiscal única entre vivos
        var duplicado = await asociados.BuscarAsync(new AsociadoFiltro(input.IdentificacionFiscal, null, null), 1, 1);
        if (duplicado.Items.Any(a => a.IdentificacionFiscal.Equals(input.IdentificacionFiscal.Trim(), StringComparison.OrdinalIgnoreCase)))
            return Result<AsociadoDto>.Fallar("Ya existe un asociado con esa identificación fiscal.");

        var idsTipos = input.TiposAsociadoIds.ToList();
        var tipos = (await tiposAsociado.ListarAsync(t => idsTipos.Contains(t.Id))).ToList();
        if (tipos.Count == 0) return Result<AsociadoDto>.Fallar("Debe seleccionar al menos un tipo de asociado.");

        var entidad = new Asociado
        {
            Codigo = await asociados.SiguienteCodigoAsync(),
            RazonSocial = input.RazonSocial.Trim(),
            NombreComercial = input.NombreComercial?.Trim(),
            IdentificacionFiscal = input.IdentificacionFiscal.Trim().ToUpperInvariant(),
            TipoPersona = input.TipoPersona,
            Telefono = input.Telefono?.Trim(),
            Email = input.Email?.Trim(),
            Direccion = input.Direccion?.Trim(),
            Ciudad = input.Ciudad?.Trim(),
            Pais = input.Pais?.Trim(),
            Notas = input.Notas?.Trim(),
            Estado = EstadoAsociado.Potencial,
            FechaRegistro = time.GetUtcNow().UtcDateTime
        };
        foreach (var t in tipos) entidad.Tipos.Add(new AsociadoTipo { TipoAsociadoId = t.Id, TipoAsociado = t });

        // Tipos sin homologación (cliente/aliado) pueden nacer Activos; los demás quedan Potencial
        if (tipos.All(t => !t.RequiereHomologacion)) entidad.CambiarEstado(EstadoAsociado.Activo);

        await repoBase.AgregarAsync(entidad);
        await uow.GuardarCambiosAsync();
        return Result<AsociadoDto>.Ok(Mapear(entidad));
    }

    public async Task<Result<AsociadoDto>> EditarAsync(Guid id, AsociadoInput input)
    {
        var validacion = ValidarInput(input);
        if (validacion != null) return Result<AsociadoDto>.Fallar(validacion);

        var entidad = await asociados.ObtenerFichaAsync(id);
        if (entidad is null) return Result<AsociadoDto>.Fallar("Asociado no encontrado.");

        var duplicado = await asociados.BuscarAsync(new AsociadoFiltro(input.IdentificacionFiscal, null, null), 1, 2);
        if (duplicado.Items.Any(a => a.Id != id && a.IdentificacionFiscal.Equals(input.IdentificacionFiscal.Trim(), StringComparison.OrdinalIgnoreCase)))
            return Result<AsociadoDto>.Fallar("Ya existe otro asociado con esa identificación fiscal.");

        var idsTipos = input.TiposAsociadoIds.ToList();
        var tipos = (await tiposAsociado.ListarAsync(t => idsTipos.Contains(t.Id))).ToList();
        if (tipos.Count == 0) return Result<AsociadoDto>.Fallar("Debe seleccionar al menos un tipo de asociado.");

        entidad.RazonSocial = input.RazonSocial.Trim();
        entidad.NombreComercial = input.NombreComercial?.Trim();
        entidad.IdentificacionFiscal = input.IdentificacionFiscal.Trim().ToUpperInvariant();
        entidad.TipoPersona = input.TipoPersona;
        entidad.Telefono = input.Telefono?.Trim();
        entidad.Email = input.Email?.Trim();
        entidad.Direccion = input.Direccion?.Trim();
        entidad.Ciudad = input.Ciudad?.Trim();
        entidad.Pais = input.Pais?.Trim();
        entidad.Notas = input.Notas?.Trim();

        entidad.Tipos.Clear();
        foreach (var t in tipos) entidad.Tipos.Add(new AsociadoTipo { TipoAsociadoId = t.Id, TipoAsociado = t });

        await uow.GuardarCambiosAsync();
        return Result<AsociadoDto>.Ok(Mapear(entidad));
    }

    public async Task<Result> AnularAsync(Guid id)
    {
        var entidad = await asociados.ObtenerFichaAsync(id);
        if (entidad is null) return Result.Fallar("Asociado no encontrado.");
        if (entidad.Estado == EstadoAsociado.Retirado) return Result.Fallar("No se puede anular un asociado retirado.");
        entidad.Anulado = true; // soft-delete + auditoría vía interceptor
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CambiarEstadoAsync(Guid id, EstadoAsociado nuevoEstado)
    {
        var entidad = await asociados.ObtenerFichaAsync(id);
        if (entidad is null) return Result.Fallar("Asociado no encontrado.");
        try
        {
            if (nuevoEstado == EstadoAsociado.Retirado) entidad.Retirar();
            else entidad.CambiarEstado(nuevoEstado);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fallar(ex.Message);
        }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    private static string? ValidarInput(AsociadoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.RazonSocial)) return "La razón social es obligatoria.";
        if (input.RazonSocial.Trim().Length > 200) return "La razón social no puede exceder 200 caracteres.";
        if (string.IsNullOrWhiteSpace(input.IdentificacionFiscal)) return "La identificación fiscal es obligatoria.";
        if (input.IdentificacionFiscal.Trim().Length > 30) return "La identificación fiscal no puede exceder 30 caracteres.";
        if (input.Email != null && input.Email.Trim().Length > 0 && !EsEmailValido(input.Email.Trim()))
            return "El correo electrónico no es válido.";
        return null;
    }

    private static bool EsEmailValido(string email) =>
        System.Net.Mail.MailAddress.TryCreate(email, out _);

    public static AsociadoDto Mapear(Asociado a) => new(
        a.Id, a.Codigo, a.RazonSocial, a.NombreComercial,
        a.IdentificacionFiscal, a.TipoPersona.ToString(), a.Estado.ToString(),
        a.Telefono, a.Email, a.Direccion, a.Ciudad, a.Pais, a.FechaRegistro,
        a.Tipos.Select(t => t.TipoAsociado.Nombre).ToList());
}
