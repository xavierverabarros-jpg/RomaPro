using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Services;

public class EmpleadoService(
    IEmpleadoRepository empleados,
    IRepository<Empleado> repoBase,
    ICatalogoRepository<Area> areas,
    ICatalogoRepository<Cargo> cargos,
    IUnitOfWork uow,
    TimeProvider time) : IEmpleadoService
{
    public async Task<PagedResult<EmpleadoDto>> BuscarAsync(EmpleadoFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await empleados.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<EmpleadoDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<EmpleadoDto?> ObtenerAsync(Guid id)
    {
        var e = await empleados.ObtenerFichaAsync(id);
        return e is null ? null : Mapear(e);
    }

    public async Task<Result<EmpleadoDto>> CrearAsync(EmpleadoInput input, string creadoPor)
    {
        var error = Validar(input);
        if (error != null) return Result<EmpleadoDto>.Fallar(error);

        if (await DocumentoDuplicadoAsync(input.DocumentoIdentidad, null))
            return Result<EmpleadoDto>.Fallar("Ya existe un empleado con ese documento de identidad.");

        var area = await areas.ObtenerPorIdAsync(input.AreaId);
        var cargo = await cargos.ObtenerPorIdAsync(input.CargoId);
        if (area is null || cargo is null) return Result<EmpleadoDto>.Fallar("Área o cargo inválidos.");

        string usuarioId;
        if (string.IsNullOrWhiteSpace(input.UsuarioId))
            return Result<EmpleadoDto>.Fallar("Debe vincular un usuario de plataforma al empleado.");
        usuarioId = input.UsuarioId.Trim();
        if (await YaTieneEmpleadoAsync(usuarioId))
            return Result<EmpleadoDto>.Fallar("Ese usuario ya está vinculado a otro empleado.");

        if (input.JefeId.HasValue)
        {
            var jefe = await repoBase.ObtenerPorIdAsync(input.JefeId.Value);
            if (jefe is null) return Result<EmpleadoDto>.Fallar("El jefe indicado no existe.");
        }

        var entidad = new Empleado
        {
            Codigo = await empleados.SiguienteCodigoAsync(),
            UsuarioId = usuarioId,
            Nombres = input.Nombres.Trim(),
            Apellidos = input.Apellidos.Trim(),
            DocumentoIdentidad = input.DocumentoIdentidad.Trim().ToUpperInvariant(),
            FechaNacimiento = input.FechaNacimiento,
            FechaIngreso = input.FechaIngreso,
            AreaId = input.AreaId,
            CargoId = input.CargoId,
            JefeId = input.JefeId,
            Telefono = input.Telefono?.Trim(),
            Notas = input.Notas?.Trim(),
            Estado = EstadoEmpleado.Activo
        };
        await repoBase.AgregarAsync(entidad);
        await uow.GuardarCambiosAsync();
        var ficha = await empleados.ObtenerFichaAsync(entidad.Id);
        return Result<EmpleadoDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result<EmpleadoDto>> EditarAsync(Guid id, EmpleadoInput input)
    {
        var error = Validar(input);
        if (error != null) return Result<EmpleadoDto>.Fallar(error);

        var entidad = await empleados.ObtenerFichaAsync(id);
        if (entidad is null) return Result<EmpleadoDto>.Fallar("Empleado no encontrado.");

        if (await DocumentoDuplicadoAsync(input.DocumentoIdentidad, id))
            return Result<EmpleadoDto>.Fallar("Ya existe otro empleado con ese documento de identidad.");

        if (entidad.UsuarioId != input.UsuarioId?.Trim())
        {
            if (string.IsNullOrWhiteSpace(input.UsuarioId))
                return Result<EmpleadoDto>.Fallar("Debe vincular un usuario de plataforma al empleado.");
            if (await YaTieneEmpleadoAsync(input.UsuarioId.Trim()))
                return Result<EmpleadoDto>.Fallar("Ese usuario ya está vinculado a otro empleado.");
            entidad.UsuarioId = input.UsuarioId.Trim();
        }

        if (input.JefeId.HasValue)
        {
            if (input.JefeId.Value == id)
                return Result<EmpleadoDto>.Fallar("Un empleado no puede ser su propio jefe.");
            var jefe = await repoBase.ObtenerPorIdAsync(input.JefeId.Value);
            if (jefe is null) return Result<EmpleadoDto>.Fallar("El jefe indicado no existe.");
        }

        entidad.Nombres = input.Nombres.Trim();
        entidad.Apellidos = input.Apellidos.Trim();
        entidad.DocumentoIdentidad = input.DocumentoIdentidad.Trim().ToUpperInvariant();
        entidad.FechaNacimiento = input.FechaNacimiento;
        entidad.FechaIngreso = input.FechaIngreso;
        entidad.AreaId = input.AreaId;
        entidad.CargoId = input.CargoId;
        entidad.JefeId = input.JefeId;
        entidad.Telefono = input.Telefono?.Trim();
        entidad.Notas = input.Notas?.Trim();

        await uow.GuardarCambiosAsync();
        var ficha = await empleados.ObtenerFichaAsync(id);
        return Result<EmpleadoDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> AnularAsync(Guid id)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Empleado no encontrado.");
        if (entidad.Estado == EstadoEmpleado.Retirado)
            return Result.Fallar("No se puede anular un empleado retirado.");
        entidad.Anulado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CambiarEstadoAsync(Guid id, EstadoEmpleado nuevoEstado)
    {
        var entidad = await repoBase.ObtenerPorIdAsync(id);
        if (entidad is null) return Result.Fallar("Empleado no encontrado.");
        try
        {
            entidad.CambiarEstado(nuevoEstado);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fallar(ex.Message);
        }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<EmpleadoDto?> ObtenerMiFichaAsync(string usuarioId)
    {
        var e = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        return e is null ? null : Mapear(e);
    }

    public async Task<IReadOnlyList<(string UsuarioId, string Email)>> UsuariosDisponiblesParaVincularAsync()
        => await empleados.UsuariosSinEmpleadoAsync();

    private async Task<bool> DocumentoDuplicadoAsync(string documento, Guid? excluirId)
    {
        var (items, _) = await empleados.BuscarAsync(new EmpleadoFiltro(documento.Trim(), null, null, null), 1, 5);
        return items.Any(e => e.Id != excluirId
            && e.DocumentoIdentidad.Equals(documento.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> YaTieneEmpleadoAsync(string usuarioId)
    {
        var existente = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        return existente is not null;
    }

    private static string? Validar(EmpleadoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Nombres)) return "Los nombres son obligatorios.";
        if (input.Nombres.Trim().Length > 100) return "Los nombres no pueden exceder 100 caracteres.";
        if (string.IsNullOrWhiteSpace(input.Apellidos)) return "Los apellidos son obligatorios.";
        if (input.Apellidos.Trim().Length > 100) return "Los apellidos no pueden exceder 100 caracteres.";
        if (string.IsNullOrWhiteSpace(input.DocumentoIdentidad)) return "El documento de identidad es obligatorio.";
        if (input.DocumentoIdentidad.Trim().Length > 30) return "El documento no puede exceder 30 caracteres.";
        if (input.FechaNacimiento >= DateTime.Today) return "La fecha de nacimiento debe ser pasada.";
        if (input.FechaIngreso > DateTime.Today.AddDays(30)) return "La fecha de ingreso no puede ser más de 30 días futura.";
        return null;
    }

    public static EmpleadoDto Mapear(Empleado e) => new(
        e.Id, e.Codigo, e.Nombres, e.Apellidos, e.NombreCompleto,
        e.DocumentoIdentidad, e.FechaNacimiento, e.FechaIngreso,
        e.AreaId, e.Area?.Nombre ?? "", e.CargoId, e.Cargo?.Nombre ?? "",
        e.JefeId, e.Jefe?.NombreCompleto, e.Telefono, e.Notas,
        e.Estado.ToString(), null);
}
