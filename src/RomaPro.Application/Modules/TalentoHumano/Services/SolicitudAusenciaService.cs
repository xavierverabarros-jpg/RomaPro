using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Services;

/// <summary>
/// Corazón del ausentismo: flujo empleado → jefatura → RRHH con IDOR server-side.
/// El saldo de vacaciones es stateless: devengado − usado (solo Aprobadas del año).
/// </summary>
public class SolicitudAusenciaService(
    ISolicitudAusenciaRepository solicitudes,
    IEmpleadoRepository empleados,
    IRepository<SolicitudAusencia> repoBase,
    ICatalogoRepository<TipoAusencia> tiposAusencia,
    ICatalogoRepository<ConfiguracionTalento> configuraciones,
    INotificacionDispatcher notificaciones,
    IUnitOfWork uow,
    TimeProvider time) : ISolicitudAusenciaService
{
    public async Task<PagedResult<SolicitudAusenciaDto>> MisSolicitudesAsync(string usuarioId, int pagina, int tamanoPagina)
    {
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (empleado is null)
            return new PagedResult<SolicitudAusenciaDto> { Pagina = pagina, TamanoPagina = tamanoPagina };

        var (items, total) = await solicitudes.BuscarPorEmpleadoAsync(empleado.Id, pagina, tamanoPagina);
        return new PagedResult<SolicitudAusenciaDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<Result<SolicitudAusenciaDto>> CrearAsync(string usuarioId, SolicitudAusenciaInput input, bool enviarDirecto)
    {
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (empleado is null) return Result<SolicitudAusenciaDto>.Fallar("El usuario no tiene expediente de empleado vinculado.");
        if (empleado.Estado != EstadoEmpleado.Activo)
            return Result<SolicitudAusenciaDto>.Fallar("Solo los empleados Activos pueden crear solicitudes.");

        var resultado = await ValidarYCrearAsync(empleado, input);
        if (!resultado.Exito) return Result<SolicitudAusenciaDto>.Fallar(resultado.Error);

        var solicitud = resultado.Valor!;
        if (enviarDirecto)
        {
            solicitud.Enviar(); // Borrador→Pendiente
            await NotificarJefaturaAsync(empleado, solicitud);
        }
        await uow.GuardarCambiosAsync();
        return Result<SolicitudAusenciaDto>.Ok(Mapear(solicitud));
    }

    public async Task<Result<SolicitudAusenciaDto>> EditarAsync(Guid solicitudId, string usuarioId, SolicitudAusenciaInput input)
    {
        // IDOR: solo el dueño edita, solo en Borrador
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (empleado is null) return Result<SolicitudAusenciaDto>.Fallar("Usuario sin expediente de empleado.");

        var solicitud = await solicitudes.ObtenerConDetallesAsync(solicitudId);
        if (solicitud is null) return Result<SolicitudAusenciaDto>.Fallar("Solicitud no encontrada.");
        if (solicitud.EmpleadoId != empleado.Id)
            return Result<SolicitudAusenciaDto>.Fallar("Solo el autor puede editar su solicitud.");
        if (solicitud.Estado != EstadoSolicitudAusencia.Borrador)
            return Result<SolicitudAusenciaDto>.Fallar("Solo las solicitudes en Borrador pueden editarse.");

        var error = ValidarFechas(input);
        if (error != null) return Result<SolicitudAusenciaDto>.Fallar(error);

        var tipo = await tiposAusencia.ObtenerPorIdAsync(input.TipoAusenciaId);
        if (tipo is null) return Result<SolicitudAusenciaDto>.Fallar("Tipo de ausencia inválido.");

        if (await solicitudes.TieneSolapamientoAsync(empleado.Id, input.FechaInicio, input.FechaFin, solicitudId))
            return Result<SolicitudAusenciaDto>.Fallar("Ya existe otra solicitud que se solapa con esas fechas.");

        if (tipo.DescuentaVacaciones)
        {
            var saldo = await CalcularSaldoAsync(empleado.Id);
            var dias = (input.FechaFin.Date - input.FechaInicio.Date).Days + 1;
            if (dias > saldo.Disponible + solicitud.DiasCalendario) // el borrador aún no cuenta como usado
                return Result<SolicitudAusenciaDto>.Fallar($"Saldo insuficiente: disponible {saldo.Disponible + solicitud.DiasCalendario} días, solicitados {dias}.");
        }

        solicitud.TipoAusenciaId = input.TipoAusenciaId;
        solicitud.FechaInicio = input.FechaInicio;
        solicitud.FechaFin = input.FechaFin;
        solicitud.Motivo = Truncar(input.Motivo, 500);
        solicitud.FijarDias();
        await uow.GuardarCambiosAsync();
        return Result<SolicitudAusenciaDto>.Ok(Mapear(solicitud));
    }

    public async Task<Result> EnviarAsync(Guid solicitudId, string usuarioId)
    {
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (empleado is null) return Result.Fallar("Usuario sin expediente de empleado.");

        var solicitud = await solicitudes.ObtenerConDetallesAsync(solicitudId);
        if (solicitud is null) return Result.Fallar("Solicitud no encontrada.");
        if (solicitud.EmpleadoId != empleado.Id)
            return Result.Fallar("Solo el autor puede enviar su solicitud.");

        try
        {
            solicitud.Enviar();
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await NotificarJefaturaAsync(empleado, solicitud);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> CancelarAsync(Guid solicitudId, string usuarioId)
    {
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (empleado is null) return Result.Fallar("Usuario sin expediente de empleado.");

        var solicitud = await solicitudes.ObtenerConDetallesAsync(solicitudId);
        if (solicitud is null) return Result.Fallar("Solicitud no encontrada.");
        if (solicitud.EmpleadoId != empleado.Id)
            return Result.Fallar("Solo el autor puede cancelar su solicitud.");

        try
        {
            solicitud.Cancelar(time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<IReadOnlyList<SolicitudAusenciaDto>> PendientesDeMiEquipoAsync(string usuarioId)
    {
        // IDOR server-side: el equipo se calcula desde el usuario autenticado
        var jefe = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (jefe is null) return Array.Empty<SolicitudAusenciaDto>();
        var pendientes = await solicitudes.PendientesDeJefaturaAsync(jefe.Id);
        return pendientes.Select(Mapear).ToList();
    }

    public async Task<Result> AprobarComoJefaturaAsync(Guid solicitudId, string usuarioId, string? observaciones)
    {
        var (solicitud, error) = await CargarValidandoJefaturaAsync(solicitudId, usuarioId);
        if (error != null) return Result.Fallar(error);

        try
        {
            solicitud!.AprobarPorJefatura(usuarioId, time.GetUtcNow().UtcDateTime);
            if (!string.IsNullOrWhiteSpace(observaciones))
                solicitud.ObservacionesAprobador = Truncar(observaciones, 500);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await NotificarEmpleadoAsync(solicitud, TipoDto.Aprobacion,
            "Ausencia aprobada por jefatura", null);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> RechazarComoJefaturaAsync(Guid solicitudId, string usuarioId, string motivo)
    {
        var (solicitud, error) = await CargarValidandoJefaturaAsync(solicitudId, usuarioId);
        if (error != null) return Result.Fallar(error);

        try
        {
            solicitud!.Rechazar(usuarioId, motivo, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await NotificarEmpleadoAsync(solicitud, TipoDto.Rechazo,
            "Ausencia rechazada", motivo);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<IReadOnlyList<SolicitudAusenciaDto>> PendientesRrhhAsync()
    {
        var pendientes = await solicitudes.PendientesDeRrhhAsync();
        return pendientes.Select(Mapear).ToList();
    }

    public async Task<Result> AprobarComoRrhhAsync(Guid solicitudId, string usuarioId)
    {
        var solicitud = await solicitudes.ObtenerConDetallesAsync(solicitudId);
        if (solicitud is null) return Result.Fallar("Solicitud no encontrada.");

        try
        {
            solicitud.AprobarPorRrhh(usuarioId, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await NotificarEmpleadoAsync(solicitud, TipoDto.Aprobacion,
            "Ausencia aprobada definitivamente", "Su solicitud fue aprobada por RRHH.");
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> RechazarComoRrhhAsync(Guid solicitudId, string usuarioId, string motivo)
    {
        var solicitud = await solicitudes.ObtenerConDetallesAsync(solicitudId);
        if (solicitud is null) return Result.Fallar("Solicitud no encontrada.");

        try
        {
            solicitud.Rechazar(usuarioId, motivo, time.GetUtcNow().UtcDateTime);
        }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await NotificarEmpleadoAsync(solicitud, TipoDto.Rechazo,
            "Ausencia rechazada por RRHH", motivo);
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<PagedResult<SolicitudAusenciaDto>> HistorialAsync(Guid? empleadoId, int pagina, int tamanoPagina)
    {
        var (items, total) = await solicitudes.HistorialAsync(empleadoId, pagina, tamanoPagina);
        return new PagedResult<SolicitudAusenciaDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<SaldoVacacionesDto> CalcularSaldoAsync(Guid empleadoId)
    {
        var empleado = await repoBaseEmpleado(empleadoId);
        var config = (await configuraciones.ListarAsync(c => !c.Anulado)).FirstOrDefault();
        var diasPorAno = config?.DiasVacacionesPorAno ?? 15;
        var hoy = time.GetUtcNow().UtcDateTime.Date;
        var anoActual = hoy.Year;

        // Devengado: años completos de servicio × días + proporción floor del año en curso
        var aniosCompletos = empleado?.AniosServicio(hoy) ?? 0;
        var inicioAno = new DateTime(anoActual, 1, 1);
        var proporcionAno = empleado != null && empleado.FechaIngreso < inicioAno
            ? 1.0
            : Math.Max(0, (hoy - (empleado?.FechaIngreso.Date ?? hoy)).Days + 1) / 365.0;
        var devengado = (int)(diasPorAno * Math.Max(aniosCompletos, 0)) + (int)Math.Floor(diasPorAno * Math.Min(proporcionAno, 1.0));

        var usados = await solicitudes.DiasVacacionesAprobadosEnAnoAsync(empleadoId, anoActual);
        var enTramite = await solicitudes.DiasVacacionesEnTramiteAsync(empleadoId, anoActual);

        return new SaldoVacacionesDto(diasPorAno, devengado, usados, Math.Max(0, devengado - usados), enTramite);
    }

    public async Task<SaldoVacacionesDto?> CalcularMiSaldoAsync(string usuarioId)
    {
        var empleado = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        return empleado is null ? null : await CalcularSaldoAsync(empleado.Id);
    }

    // ── helpers ──────────────────────────────────────────────

    private async Task<Result<SolicitudAusencia>> ValidarYCrearAsync(Empleado empleado, SolicitudAusenciaInput input)
    {
        var error = ValidarFechas(input);
        if (error != null) return Result<SolicitudAusencia>.Fallar(error);

        var tipo = await tiposAusencia.ObtenerPorIdAsync(input.TipoAusenciaId);
        if (tipo is null) return Result<SolicitudAusencia>.Fallar("Tipo de ausencia inválido.");
        if (tipo.RequiereDocumentoSoporte && string.IsNullOrWhiteSpace(input.Motivo))
            return Result<SolicitudAusencia>.Fallar($"El tipo '{tipo.Nombre}' requiere indicar el motivo/documento soporte.");

        if (await solicitudes.TieneSolapamientoAsync(empleado.Id, input.FechaInicio, input.FechaFin, null))
            return Result<SolicitudAusencia>.Fallar("Ya existe otra solicitud que se solapa con esas fechas.");

        var dias = (input.FechaFin.Date - input.FechaInicio.Date).Days + 1;

        // Regla de saldo: solo los tipos que descuentan vacaciones
        if (tipo.DescuentaVacaciones)
        {
            var saldo = await CalcularSaldoAsync(empleado.Id);
            if (dias > saldo.Disponible)
                return Result<SolicitudAusencia>.Fallar($"Saldo insuficiente: disponible {saldo.Disponible} días, solicitados {dias}.");
        }

        var solicitud = new SolicitudAusencia
        {
            EmpleadoId = empleado.Id,
            TipoAusenciaId = input.TipoAusenciaId,
            FechaInicio = input.FechaInicio,
            FechaFin = input.FechaFin,
            Motivo = Truncar(input.Motivo, 500),
            Estado = EstadoSolicitudAusencia.Borrador
        };
        solicitud.FijarDias();
        await repoBase.AgregarAsync(solicitud);
        return Result<SolicitudAusencia>.Ok(solicitud);
    }

    private async Task<(SolicitudAusencia? Solicitud, string? Error)> CargarValidandoJefaturaAsync(Guid solicitudId, string usuarioId)
    {
        var jefe = await empleados.ObtenerPorUsuarioAsync(usuarioId);
        if (jefe is null) return (null, "Usuario sin expediente de empleado (no es jefatura válida).");

        var solicitud = await solicitudes.ObtenerConDetallesAsync(solicitudId);
        if (solicitud is null) return (null, "Solicitud no encontrada.");

        // IDOR: solo el jefe ASIGNADO del empleado puede aprobar
        if (solicitud.Empleado.JefeId != jefe.Id)
            return (null, "Solo el jefe del empleado puede aprobar esta solicitud.");

        return (solicitud, null);
    }

    private async Task<Empleado?> repoBaseEmpleado(Guid id) => await empleados.ObtenerFichaAsync(id);

    // ── notificaciones (fail-soft: el dispatcher nunca rompe el flujo) ──────

    /// <summary>Avisa a la jefatura del empleado que hay una solicitud pendiente.</summary>
    private async Task NotificarJefaturaAsync(Empleado empleado, SolicitudAusencia solicitud)
    {
        if (empleado.JefeId.HasValue)
        {
            var jefe = await empleados.ObtenerFichaAsync(empleado.JefeId.Value);
            if (jefe?.UsuarioId is { Length: > 0 } jefeUsuarioId)
                await notificaciones.NotificarAsync(jefeUsuarioId, TipoDto.Aprobacion,
                    $"Solicitud de ausencia pendiente: {empleado.NombreCompleto}",
                    $"{solicitud.TipoAusencia.Nombre} del {solicitud.FechaInicio:dd/MM/yyyy} al {solicitud.FechaFin:dd/MM/yyyy} ({solicitud.DiasCalendario} día(s)).",
                    "/TalentoHumano/Aprobaciones/PendientesJefatura");
        }
    }

    /// <summary>Avisa al empleado dueño de la solicitud el resultado de su trámite.</summary>
    private async Task NotificarEmpleadoAsync(SolicitudAusencia solicitud, TipoDto tipo, string titulo, string? detalle)
    {
        var empleado = solicitud.Empleado ?? await empleados.ObtenerFichaAsync(solicitud.EmpleadoId);
        if (empleado?.UsuarioId is { Length: > 0 } usuarioId)
            await notificaciones.NotificarAsync(usuarioId, tipo, titulo,
                $"{solicitud.TipoAusencia.Nombre} del {solicitud.FechaInicio:dd/MM/yyyy} al {solicitud.FechaFin:dd/MM/yyyy}" +
                (string.IsNullOrWhiteSpace(detalle) ? "" : $" — {detalle}"),
                "/TalentoHumano/MisSolicitudes");
    }

    private static string? ValidarFechas(SolicitudAusenciaInput input)
    {
        if (input.FechaFin < input.FechaInicio) return "La fecha de fin no puede ser anterior a la de inicio.";
        if (input.FechaInicio < DateTime.Today.AddDays(-7)) return "La fecha de inicio no puede ser más de 7 días en el pasado.";
        return null;
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);

    public static SolicitudAusenciaDto Mapear(SolicitudAusencia s) => new(
        s.Id, s.EmpleadoId, s.TipoAusenciaId, s.Empleado?.NombreCompleto ?? "", s.TipoAusencia.Nombre,
        s.FechaInicio, s.FechaFin, s.DiasCalendario, s.Estado.ToString(), s.Motivo,
        s.AprobadaPorJefaturaPor, s.AprobadaPorJefaturaFecha,
        s.AprobadaPorRrhhPor, s.AprobadaPorRrhhFecha,
        s.MotivoRechazo, s.TipoAusencia.DescuentaVacaciones);
}
