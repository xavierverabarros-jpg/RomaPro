using RomaPro.Application.Common;
using RomaPro.Application.Common.Interfaces;
using RomaPro.Application.Modules.Notificaciones.Interfaces;
using RomaPro.Application.Modules.Oficios.Dtos;
using RomaPro.Application.Modules.Oficios.Interfaces;
using RomaPro.Application.Modules.TalentoHumano.Interfaces;
using RomaPro.Domain.Entities.Oficios;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.Oficios.Services;

/// <summary>
/// Control de oficios: flujo Elaboración → Revisión → Firma → Emisión → Respuesta.
/// La numeración es server-side por serie (no editable por el cliente). El responsable
/// de respuesta recibe notificación al asignarse y su plazo alimenta las alertas.
/// </summary>
public class OficioService(
    IOficioRepository oficios,
    IOficiosCatalogoRepository catalogos,
    IEmpleadoRepository empleados,
    IFileStorage storage,
    INotificacionDispatcher notificaciones,
    IRepository<Oficio> repoBase,
    IUnitOfWork uow,
    TimeProvider time) : IOficioService
{
    public async Task<PagedResult<OficioDto>> BuscarAsync(OficioFiltro filtro, int pagina, int tamanoPagina)
    {
        var (items, total) = await oficios.BuscarAsync(filtro, pagina, tamanoPagina);
        return new PagedResult<OficioDto>
        {
            Items = items.Select(Mapear).ToList(),
            TotalRegistros = total, Pagina = pagina, TamanoPagina = tamanoPagina
        };
    }

    public async Task<OficioDto?> ObtenerAsync(Guid id)
    {
        var o = await oficios.ObtenerConDetallesAsync(id);
        return o is null ? null : Mapear(o);
    }

    public async Task<Result<OficioDto>> CrearAsync(OficioInput input, string usuarioNombre)
    {
        var error = await ValidarAsync(input);
        if (error != null) return Result<OficioDto>.Fallar(error);

        var serie = await catalogos.ObtenerSerieAsync(input.SerieId);
        if (serie is null) return Result<OficioDto>.Fallar("Serie inválida.");

        var hoy = time.GetUtcNow().UtcDateTime;
        var numero = serie.UltimoNumero + 1;
        var codigo = $"{serie.Prefijo}-{hoy.Year}-{numero:D4}";

        var oficio = new Oficio
        {
            Codigo = codigo,
            SerieId = input.SerieId,
            TipoOficioId = input.TipoOficioId,
            Direccion = input.Direccion,
            Asunto = input.Asunto.Trim(),
            Destinatario = input.Destinatario.Trim(),
            Dependencia = Truncar(input.Dependencia, 150),
            FechaOficio = input.FechaOficio,
            RespondeAOficioId = input.RespondeAOficioId,
            ResponsableRespuestaId = input.ResponsableRespuestaId,
            PlazoRespuesta = input.PlazoRespuesta,
            CreadoPor = usuarioNombre,
            Estado = EstadoOficio.Elaboracion
        };

        // Correlativo atómico por serie: se incrementa con el oficio en la misma transacción
        serie.UltimoNumero = numero;

        await repoBase.AgregarAsync(oficio);
        await uow.GuardarCambiosAsync();

        await NotificarResponsableAsync(oficio);
        var ficha = await oficios.ObtenerConDetallesAsync(oficio.Id);
        return Result<OficioDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result<OficioDto>> EditarAsync(Guid id, OficioInput input, Stream? archivo, string? nombreArchivo)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result<OficioDto>.Fallar("Oficio no encontrado.");
        if (oficio.Estado != EstadoOficio.Elaboracion)
            return Result<OficioDto>.Fallar("Solo los oficios en Elaboración pueden editarse.");

        var error = await ValidarAsync(input);
        if (error != null) return Result<OficioDto>.Fallar(error);

        oficio.TipoOficioId = input.TipoOficioId;
        oficio.Direccion = input.Direccion;
        oficio.Asunto = input.Asunto.Trim();
        oficio.Destinatario = input.Destinatario.Trim();
        oficio.Dependencia = Truncar(input.Dependencia, 150);
        oficio.FechaOficio = input.FechaOficio;
        oficio.RespondeAOficioId = input.RespondeAOficioId;
        oficio.ResponsableRespuestaId = input.ResponsableRespuestaId;
        oficio.PlazoRespuesta = input.PlazoRespuesta;

        if (archivo != null)
        {
            try
            {
                var ruta = await storage.GuardarAsync(id, nombreArchivo!, archivo);
                if (oficio.RutaAlmacenada != null) storage.Eliminar(oficio.RutaAlmacenada);
                oficio.NombreArchivo = Sanitizar(nombreArchivo!);
                oficio.RutaAlmacenada = ruta;
                oficio.TamanoBytes = archivo.Length;
            }
            catch (InvalidOperationException ex)
            {
                return Result<OficioDto>.Fallar(ex.Message);
            }
        }

        await uow.GuardarCambiosAsync();
        await NotificarResponsableAsync(oficio);
        var ficha = await oficios.ObtenerConDetallesAsync(id);
        return Result<OficioDto>.Ok(Mapear(ficha!));
    }

    public async Task<Result> EliminarAdjuntoAsync(Guid id)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        if (oficio.Estado != EstadoOficio.Elaboracion)
            return Result.Fallar("Solo los oficios en Elaboración permiten quitar el adjunto.");
        if (oficio.RutaAlmacenada is null) return Result.Fallar("El oficio no tiene adjunto.");
        storage.Eliminar(oficio.RutaAlmacenada);
        oficio.NombreArchivo = null;
        oficio.RutaAlmacenada = null;
        oficio.TamanoBytes = 0;
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid id)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio?.RutaAlmacenada is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(oficio.RutaAlmacenada);
        return (contenido, contentType, oficio.NombreArchivo ?? "adjunto");
    }

    // ── flujo de estados ────────────────────────────────────────────────────

    public async Task<Result> EnviarARevisionAsync(Guid id, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.EnviarARevision(usuario, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();

        await notificaciones.NotificarConPermisoAsync(OficiosPermissions.OficioRevisar, TipoDto.Aprobacion,
            $"Oficio {oficio.Codigo} pendiente de revisión",
            $"{oficio.Asunto} — enviado por {oficio.CreadoPor}",
            $"/Oficios/Oficios/Detalle/{oficio.Id}");
        return Result.Ok();
    }

    public async Task<Result> AprobarRevisionAsync(Guid id, string usuario, string? observaciones)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.AprobarRevision(usuario, time.GetUtcNow().UtcDateTime, observaciones); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();

        await notificaciones.NotificarConPermisoAsync(OficiosPermissions.OficioFirmar, TipoDto.Aprobacion,
            $"Oficio {oficio.Codigo} listo para firma",
            $"{oficio.Asunto} — revisado por {usuario}",
            $"/Oficios/Oficios/Detalle/{oficio.Id}");
        return Result.Ok();
    }

    public async Task<Result> DevolverAsync(Guid id, string usuario, string observaciones)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.Devolver(usuario, time.GetUtcNow().UtcDateTime, observaciones); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();

        await notificaciones.NotificarConPermisoAsync(OficiosPermissions.OficioEditar, TipoDto.Rechazo,
            $"Oficio {oficio.Codigo} devuelto para corrección",
            observaciones,
            $"/Oficios/Oficios/Detalle/{oficio.Id}");
        return Result.Ok();
    }

    public async Task<Result> FirmarAsync(Guid id, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.Firmar(usuario, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();

        await NotificarResponsableAsync(oficio, "emitido y pendiente de respuesta");
        return Result.Ok();
    }

    public async Task<Result> RegistrarRespuestaAsync(Guid id, string resumen, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.RegistrarRespuesta(resumen, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid id, string motivo, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.Anular(motivo, usuario, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<IReadOnlyList<Oficio>> PorVencerAsync(int dias)
    {
        var hoy = time.GetUtcNow().UtcDateTime;
        var todos = await oficios.EmitidosConPlazoAsync();
        return todos.Where(o => o.PorVencer(hoy, dias) || o.EstaVencido(hoy)).ToList();
    }

    public async Task<IReadOnlyList<OficioDto>> PendientesRespuestaAsync()
    {
        var lista = await oficios.EmitidosAsync();
        return lista.OrderBy(o => o.PlazoRespuesta ?? DateTime.MaxValue).Select(Mapear).ToList();
    }

    // ── helpers ─────────────────────────────────────────────────────────────

    private async Task<string?> ValidarAsync(OficioInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Asunto)) return "El asunto es obligatorio.";
        if (input.Asunto.Trim().Length > 300) return "El asunto no puede exceder 300 caracteres.";
        if (string.IsNullOrWhiteSpace(input.Destinatario)) return "El destinatario es obligatorio.";
        if (input.Destinatario.Trim().Length > 300) return "El destinatario no puede exceder 300 caracteres.";
        if (input.FechaOficio > DateTime.Today) return "La fecha del oficio no puede ser futura.";
        if (input.FechaOficio < DateTime.Today.AddYears(-5)) return "La fecha del oficio no puede ser mayor a 5 años en el pasado.";
        if (input.PlazoRespuesta.HasValue && input.PlazoRespuesta.Value.Date < DateTime.Today)
            return "El plazo de respuesta no puede ser una fecha pasada.";
        if (input.RespondeAOficioId.HasValue && input.RespondeAOficioId.Value == Guid.Empty)
            return "Oficio de referencia inválido.";
        return null;
    }

    /// <summary>Notifica al responsable de respuesta (fail-soft).</summary>
    private async Task NotificarResponsableAsync(Oficio oficio, string contexto = "asignado a usted")
    {
        if (!oficio.ResponsableRespuestaId.HasValue) return;
        var empleado = await empleados.ObtenerFichaAsync(oficio.ResponsableRespuestaId.Value);
        if (empleado?.UsuarioId is not { Length: > 0 } usuarioId) return;
        var plazo = oficio.PlazoRespuesta.HasValue ? $" — plazo {oficio.PlazoRespuesta.Value:dd/MM/yyyy}" : "";
        await notificaciones.NotificarAsync(usuarioId, TipoDto.Informativa,
            $"Oficio {oficio.Codigo} {contexto}",
            $"{oficio.Asunto}{plazo}",
            $"/Oficios/Oficios/Detalle/{oficio.Id}");
    }

    private static string? Truncar(string? texto, int max) =>
        texto == null ? null : (texto.Length > max ? texto[..max] : texto);

    private static string Sanitizar(string nombre)
    {
        var seguro = Path.GetFileName(nombre.Replace('\0', ' '));
        return seguro.Length > 260 ? seguro[..260] : seguro;
    }

    public static OficioDto Mapear(Oficio o) => new(
        o.Id, o.Codigo, o.SerieId, o.Serie?.Nombre ?? "", o.TipoOficioId, o.TipoOficio?.Nombre ?? "",
        o.Direccion.ToString(), o.Estado.ToString(), o.Asunto, o.Destinatario, o.Dependencia,
        o.FechaOficio, o.RespondeAOficioId, o.RespondeA?.Codigo,
        o.ResponsableRespuestaId, o.ResponsableRespuesta?.NombreCompleto, o.PlazoRespuesta,
        o.RespondidaFecha, o.ResumenRespuesta,
        o.CreadoPor, o.RevisadoPor, o.RevisadoFecha, o.ObservacionesRevision,
        o.FirmadoPor, o.FirmadoFecha, o.EmitidoPor, o.EmitidoFecha,
        o.MotivoAnulacion, o.NombreArchivo, o.TamanoBytes,
        Vencido: o.EstaVencido(DateTime.Today), PorVencer: o.PorVencer(DateTime.Today, 7),
        EsEditable: o.Estado == EstadoOficio.Elaboracion);
}
