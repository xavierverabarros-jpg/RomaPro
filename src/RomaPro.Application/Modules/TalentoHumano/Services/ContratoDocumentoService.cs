using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Services;

public class ContratoService(
    IRepository<Contrato> contratos,
    IRepository<Empleado> empleados,
    ICatalogoRepository<TipoContrato> tiposContrato,
    IFileStorage storage,
    IUnitOfWork uow,
    TimeProvider time) : IContratoService
{
    public async Task<IReadOnlyList<ContratoDto>> ListarPorEmpleadoAsync(Guid empleadoId)
    {
        var lista = await contratos.ListarAsync(c => c.EmpleadoId == empleadoId, c => c.TipoContrato);
        var hoy = time.GetUtcNow().UtcDateTime;
        return lista
            .OrderByDescending(c => c.FechaInicio)
            .Select(c => Mapear(c, hoy))
            .ToList();
    }

    public async Task<IReadOnlyList<ContratoDto>> PorVencerAsync(int dias)
    {
        var lista = await contratos.ListarAsync(
            c => c.Estado == EstadoContrato.Vigente && c.FechaFin != null, c => c.Empleado, c => c.TipoContrato);
        var hoy = time.GetUtcNow().UtcDateTime;
        return lista.Where(c => c.PorVencer(hoy, dias) || c.EstaVencido(hoy))
            .Select(c => Mapear(c, hoy)).ToList();
    }

    public async Task<Result<ContratoDto>> CrearAsync(Guid empleadoId, ContratoInput input, Stream? archivo, string? nombreArchivo)
    {
        var error = Validar(input);
        if (error != null) return Result<ContratoDto>.Fallar(error);

        var empleado = await empleados.ObtenerPorIdAsync(empleadoId);
        if (empleado is null) return Result<ContratoDto>.Fallar("Empleado no encontrado.");

        var tipo = await tiposContrato.ObtenerPorIdAsync(input.TipoContratoId);
        if (tipo is null) return Result<ContratoDto>.Fallar("Tipo de contrato inválido.");

        // Regla de consistencia: indefinido sin FechaFin; a plazo fijo con FechaFin
        if (tipo.EsIndefinido && input.FechaFin.HasValue)
            return Result<ContratoDto>.Fallar("Un contrato indefinido no lleva fecha de fin.");
        if (!tipo.EsIndefinido && !input.FechaFin.HasValue)
            return Result<ContratoDto>.Fallar("Un contrato a plazo fijo requiere fecha de fin.");

        string? ruta = null;
        if (archivo is not null)
        {
            try
            {
                ruta = await storage.GuardarAsync(empleadoId, nombreArchivo!, archivo);
            }
            catch (InvalidOperationException ex)
            {
                return Result<ContratoDto>.Fallar(ex.Message);
            }
        }

        var contrato = new Contrato
        {
            EmpleadoId = empleadoId,
            TipoContratoId = input.TipoContratoId,
            FechaInicio = input.FechaInicio,
            FechaFin = input.FechaFin,
            Salario = input.Salario,
            Estado = EstadoContrato.Vigente,
            NombreArchivo = ruta is null ? null : Sanitizar(nombreArchivo!),
            RutaAlmacenada = ruta,
            TamanoBytes = archivo?.Length ?? 0
        };
        await contratos.AgregarAsync(contrato);
        await uow.GuardarCambiosAsync();
        return Result<ContratoDto>.Ok(Mapear(contrato, time.GetUtcNow().UtcDateTime));
    }

    public async Task<Result> EditarAsync(Guid contratoId, ContratoInput input)
    {
        var error = Validar(input);
        if (error != null) return Result.Fallar(error);

        var contrato = await contratos.ObtenerPorIdAsync(contratoId, c => c.TipoContrato);
        if (contrato is null) return Result.Fallar("Contrato no encontrado.");
        if (contrato.Estado != EstadoContrato.Vigente)
            return Result.Fallar("Solo un contrato Vigente puede editarse.");

        var tipo = contrato.TipoContrato;
        if (tipo.EsIndefinido && input.FechaFin.HasValue)
            return Result.Fallar("Un contrato indefinido no lleva fecha de fin.");
        if (!tipo.EsIndefinido && !input.FechaFin.HasValue)
            return Result.Fallar("Un contrato a plazo fijo requiere fecha de fin.");

        contrato.FechaInicio = input.FechaInicio;
        contrato.FechaFin = input.FechaFin;
        contrato.Salario = input.Salario;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> FinalizarAsync(Guid contratoId)
    {
        var contrato = await contratos.ObtenerPorIdAsync(contratoId);
        if (contrato is null) return Result.Fallar("Contrato no encontrado.");
        try
        {
            contrato.Finalizar();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fallar(ex.Message);
        }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid contratoId)
    {
        var contrato = await contratos.ObtenerPorIdAsync(contratoId);
        if (contrato is null) return Result.Fallar("Contrato no encontrado.");
        try
        {
            contrato.Anular();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Fallar(ex.Message);
        }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAsync(Guid contratoId)
    {
        var contrato = await contratos.ObtenerPorIdAsync(contratoId);
        if (contrato?.RutaAlmacenada is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(contrato.RutaAlmacenada);
        return (contenido, contentType, contrato.NombreArchivo ?? "contrato");
    }

    private static string? Validar(ContratoInput input)
    {
        if (input.FechaInicio == default) return "La fecha de inicio es obligatoria.";
        if (input.FechaFin.HasValue && input.FechaFin.Value < input.FechaInicio)
            return "La fecha de fin no puede ser anterior a la de inicio.";
        if (input.Salario < 0) return "El salario no puede ser negativo.";
        return null;
    }

    private static string Sanitizar(string nombre)
    {
        var seguro = Path.GetFileName(nombre.Replace('\0', ' '));
        return seguro.Length > 260 ? seguro[..260] : seguro;
    }

    public static ContratoDto Mapear(Contrato c, DateTime hoy) => new(
        c.Id, c.EmpleadoId, c.TipoContrato.Nombre, c.FechaInicio, c.FechaFin,
        c.Salario, c.Estado.ToString(), c.NombreArchivo,
        c.EstaVencido(hoy), c.PorVencer(hoy, 30));
}
