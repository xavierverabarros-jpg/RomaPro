using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Asociados.Dtos;
using RomaPro.Application.Modules.Asociados.Interfaces;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Services;

public class ContactoService(
    IRepository<ContactoAsociado> contactos,
    IRepository<Interaccion> interacciones,
    IRepository<Asociado> asociados,
    IUnitOfWork uow) : IContactoService
{
    public async Task<IReadOnlyList<ContactoDto>> ListarPorAsociadoAsync(Guid asociadoId)
    {
        var lista = await contactos.ListarAsync(c => c.AsociadoId == asociadoId);
        return lista.Select(Mapear).OrderByDescending(c => c.EsPrincipal).ThenBy(c => c.Nombre).ToList();
    }

    public async Task<Result<ContactoDto>> CrearAsync(Guid asociadoId, ContactoInput input)
    {
        var error = Validar(input);
        if (error != null) return Result<ContactoDto>.Fallar(error);

        var asociado = await asociados.ObtenerPorIdAsync(asociadoId);
        if (asociado is null) return Result<ContactoDto>.Fallar("Asociado no encontrado.");

        var contacto = new ContactoAsociado
        {
            AsociadoId = asociadoId,
            Nombre = input.Nombre.Trim(),
            Cargo = input.Cargo?.Trim(),
            Telefono = input.Telefono?.Trim(),
            Email = input.Email?.Trim(),
            EsPrincipal = input.EsPrincipal
        };
        if (input.EsPrincipal) await QuitarPrincipalPrevio(asociadoId, null);

        await contactos.AgregarAsync(contacto);
        await uow.GuardarCambiosAsync();
        return Result<ContactoDto>.Ok(Mapear(contacto));
    }

    public async Task<Result<ContactoDto>> EditarAsync(Guid contactoId, ContactoInput input)
    {
        var error = Validar(input);
        if (error != null) return Result<ContactoDto>.Fallar(error);

        var contacto = await contactos.ObtenerPorIdAsync(contactoId);
        if (contacto is null) return Result<ContactoDto>.Fallar("Contacto no encontrado.");

        if (input.EsPrincipal && !contacto.EsPrincipal)
            await QuitarPrincipalPrevio(contacto.AsociadoId, contactoId);

        contacto.Nombre = input.Nombre.Trim();
        contacto.Cargo = input.Cargo?.Trim();
        contacto.Telefono = input.Telefono?.Trim();
        contacto.Email = input.Email?.Trim();
        contacto.EsPrincipal = input.EsPrincipal;
        await uow.GuardarCambiosAsync();
        return Result<ContactoDto>.Ok(Mapear(contacto));
    }

    public async Task<Result> EliminarAsync(Guid contactoId)
    {
        var contacto = await contactos.ObtenerPorIdAsync(contactoId);
        if (contacto is null) return Result.Fallar("Contacto no encontrado.");
        contacto.Anulado = true;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<IReadOnlyList<InteraccionDto>> ListarInteraccionesAsync(Guid asociadoId)
    {
        var lista = await interacciones.ListarAsync(i => i.AsociadoId == asociadoId, i => (object?)i.Contacto!);
        return lista.Select(MapearInteraccion).OrderByDescending(i => i.Fecha).ToList();
    }

    public async Task<Result> RegistrarInteraccionAsync(Guid asociadoId, InteraccionInput input, string registradaPor)
    {
        var asociado = await asociados.ObtenerPorIdAsync(asociadoId);
        if (asociado is null) return Result.Fallar("Asociado no encontrado.");
        if (string.IsNullOrWhiteSpace(input.Resumen)) return Result.Fallar("El resumen es obligatorio.");

        var interaccion = new Interaccion
        {
            AsociadoId = asociadoId,
            ContactoId = input.ContactoId,
            Fecha = input.Fecha,
            Tipo = input.Tipo,
            Resumen = input.Resumen.Trim(),
            RegistradaPor = registradaPor
        };
        await interacciones.AgregarAsync(interaccion);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    private async Task QuitarPrincipalPrevio(Guid asociadoId, Guid? exceptoId)
    {
        var previos = await contactos.ListarAsync(c => c.AsociadoId == asociadoId && c.EsPrincipal);
        foreach (var previo in previos.Where(p => p.Id != exceptoId)) previo.EsPrincipal = false;
    }

    private static string? Validar(ContactoInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre)) return "El nombre del contacto es obligatorio.";
        if (input.Email != null && input.Email.Trim().Length > 0 && !System.Net.Mail.MailAddress.TryCreate(input.Email.Trim(), out _))
            return "El correo electrónico no es válido.";
        return null;
    }

    private static ContactoDto Mapear(ContactoAsociado c) => new(c.Id, c.Nombre, c.Cargo, c.Telefono, c.Email, c.EsPrincipal);

    private static InteraccionDto MapearInteraccion(Interaccion i) => new(
        i.Id, i.Fecha, i.Tipo.ToString(), i.Resumen, i.Contacto?.Nombre, i.RegistradaPor);
}

public class EvaluacionService(
    IRepository<EvaluacionProveedor> evaluaciones,
    IRepository<Asociado> asociados,
    IUnitOfWork uow) : IEvaluacionService
{
    public async Task<IReadOnlyList<EvaluacionDto>> ListarPorAsociadoAsync(Guid asociadoId)
    {
        var lista = await evaluaciones.ListarAsync(e => e.AsociadoId == asociadoId);
        return lista.Select(Mapear).OrderByDescending(e => e.Anio).ThenByDescending(e => e.Mes).ToList();
    }

    public async Task<Result<EvaluacionDto>> CrearAsync(Guid asociadoId, EvaluacionInput input, string evaluadoPor)
    {
        var asociado = await asociados.ObtenerPorIdAsync(asociadoId);
        if (asociado is null) return Result<EvaluacionDto>.Fallar("Asociado no encontrado.");

        // Validación de dominio (rango 0-100, año/mes) antes de persistir
        var candidata = new EvaluacionProveedor
        {
            AsociadoId = asociadoId, Anio = input.Anio, Mes = input.Mes,
            Cumplimiento = input.Cumplimiento, Calidad = input.Calidad, Plazos = input.Plazos,
            Comentarios = input.Comentarios, EvaluadoPor = evaluadoPor
        };
        try
        {
            candidata.Validar();
        }
        catch (InvalidOperationException ex)
        {
            return Result<EvaluacionDto>.Fallar(ex.Message);
        }

        // Duplicado mismo período
        var existentes = await evaluaciones.ListarAsync(e => e.AsociadoId == asociadoId && e.Anio == input.Anio && e.Mes == input.Mes);
        if (existentes.Count > 0) return Result<EvaluacionDto>.Fallar($"Ya existe una evaluación para {input.Mes:00}/{input.Anio}.");

        await evaluaciones.AgregarAsync(candidata);
        await uow.GuardarCambiosAsync();
        return Result<EvaluacionDto>.Ok(Mapear(candidata));
    }

    private static EvaluacionDto Mapear(EvaluacionProveedor e) => new(
        e.Id, e.Anio, e.Mes, e.Cumplimiento, e.Calidad, e.Plazos, e.Promedio, e.Comentarios, e.EvaluadoPor);
}
