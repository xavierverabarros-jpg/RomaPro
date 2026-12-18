using System.Text;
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
    IPdfFirmaVerifier firmaVerifier,
    INotificacionDispatcher notificaciones,
    IRepository<Oficio> repoBase,
    IUnitOfWork uow,
    TimeProvider time) : IOficioService
{
    /// <summary>Tamaño máximo de PDF del repositorio documental (10 MB).</summary>
    public const long FileStorageTamanoMaximo = 10 * 1024 * 1024;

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
            Destinatario = input.Destinatario?.Trim() ?? "",
            Dependencia = Truncar(input.Dependencia, 150),
            FechaOficio = input.FechaOficio,
            RespondeAOficioId = input.RespondeAOficioId,
            ResponsableRespuestaId = input.ResponsableRespuestaId,
            PlazoRespuesta = input.PlazoRespuesta,
            CreadoPor = usuarioNombre,
            Estado = EstadoOficio.Elaboracion
        };
        SincronizarParticipantes(oficio, input);

        // Correlativo atómico por serie: se incrementa con el oficio en la misma transacción
        serie.UltimoNumero = numero;

        RegistrarBitacora(oficio, usuarioNombre, "Creado", $"Oficio {codigo} creado en Elaboración");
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
        oficio.Destinatario = input.Destinatario?.Trim() ?? "";
        oficio.Dependencia = Truncar(input.Dependencia, 150);
        oficio.FechaOficio = input.FechaOficio;
        oficio.RespondeAOficioId = input.RespondeAOficioId;
        oficio.ResponsableRespuestaId = input.ResponsableRespuestaId;
        oficio.PlazoRespuesta = input.PlazoRespuesta;
        SincronizarParticipantes(oficio, input);

        // Repositorio documental: si llegó un PDF nuevo en la misma edición se sube
        // como versión nueva (SubirDocumentoAsync); EditarAsync ya no toca archivos.
        if (archivo is { Length: > 0 })
        {
            await uow.GuardarCambiosAsync();
            var subida = await SubirDocumentoAsync(id, archivo, nombreArchivo!, "sistema");
            if (!subida.Exito) return Result<OficioDto>.Fallar(subida.Error!);
        }
        else
        {
            await uow.GuardarCambiosAsync();
        }
        await NotificarResponsableAsync(oficio);
        var ficha = await oficios.ObtenerConDetallesAsync(id);
        return Result<OficioDto>.Ok(Mapear(ficha!));
    }

    // ── Repositorio documental: versiones de PDF, bitácora e integridad ─────

    /// <summary>
    /// Sube una versión nueva de documento (solo PDF). En Elaboración: acepta
    /// firmado o sin firma (queda marcado). Fuera de Elaboración: el documento
    /// está sellado — solo se exige firma verificada al emitir (FirmarAsync).
    /// Versiones anteriores quedan "Sustituidas"; nunca se borran ni se pisan.
    /// </summary>
    public async Task<Result<OficioDto>> SubirDocumentoAsync(Guid id, Stream archivo, string nombreArchivo, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result<OficioDto>.Fallar("Oficio no encontrado.");
        if (oficio.Estado != EstadoOficio.Elaboracion)
            return Result<OficioDto>.Fallar("El documento está sellado: solo puede reemplazarse mientras el oficio está en Elaboración.");

        if (archivo.Length > FileStorageTamanoMaximo)
            return Result<OficioDto>.Fallar($"El PDF excede el máximo de {FileStorageTamanoMaximo / 1024 / 1024} MB.");

        using var ms = new MemoryStream();
        await archivo.CopyToAsync(ms);
        var bytes = ms.ToArray();

        if (bytes.Length < 5 || Encoding.ASCII.GetString(bytes, 0, 5) != "%PDF-")
            return Result<OficioDto>.Fallar("Solo se admiten documentos PDF (el contenido no es un PDF válido).");

        // Firma electrónica: verificada, o sin firma (en Elaboración se permite subir
        // sin firmar; la firma se exige al firmar/emitir el oficio)
        var firma = firmaVerifier.Verificar(bytes);
        if (firma.Estado == EstadoFirmaPdf.FirmaInvalida)
            return Result<OficioDto>.Fallar($"El PDF tiene una firma electrónica inválida: {firma.Error}. " +
                "El documento fue alterado después de firmarse o la firma está corrupta.");

        try
        {
            var (ruta, hash) = await storage.GuardarPorHashAsync(id, bytes);
            var version = oficio.Documentos.Count == 0 ? 1 : oficio.Documentos.Max(d => d.Version) + 1;

            foreach (var d in oficio.Documentos.Where(d => d.Estado == EstadoDocumentoOficio.Vigente))
                d.Estado = EstadoDocumentoOficio.Sustituida;

            var documento = new OficioDocumento
            {
                OficioId = id,
                Version = version,
                Estado = EstadoDocumentoOficio.Vigente,
                EstadoFirma = firma.Estado,
                Firmante = firma.Firmante,
                NombreOriginal = Sanitizar(nombreArchivo),
                RutaAlmacenada = ruta,
                HashSha256 = hash,
                TamanoBytes = bytes.Length,
                SubidoPor = usuario,
                SubidoFecha = time.GetUtcNow().UtcDateTime
            };
            oficios.AgregarDocumento(documento); // Added explícito

            RegistrarBitacora(oficio, usuario,
                version == 1 ? "DocumentoSubido" : "DocumentoReemplazado",
                version == 1
                    ? $"Versión {version}: {documento.NombreOriginal} (SHA-256 {hash[..12]}…, firma: {(firma.Estado == EstadoFirmaPdf.FirmaVerificada ? $"verificada, firmante {firma.Firmante}" : "sin firma")})"
                    : $"Versión {version} reemplaza a la {version - 1}: {documento.NombreOriginal} (SHA-256 {hash[..12]}…)");

            await uow.GuardarCambiosAsync();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            return Result<OficioDto>.Fallar($"No se pudo guardar el documento: {ex.Message}");
        }

        var ficha = await oficios.ObtenerConDetallesAsync(id);
        return Result<OficioDto>.Ok(Mapear(ficha!));
    }

    /// <summary>Retira el documento vigente (solo en Elaboración). La versión queda "Retirada" como histórico.</summary>
    public async Task<Result<OficioDto>> RetirarDocumentoAsync(Guid id, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result<OficioDto>.Fallar("Oficio no encontrado.");
        if (oficio.Estado != EstadoOficio.Elaboracion)
            return Result<OficioDto>.Fallar("El documento está sellado: no puede retirarse fuera de Elaboración.");

        var vigente = oficio.Documentos.FirstOrDefault(d => d.Estado == EstadoDocumentoOficio.Vigente);
        if (vigente is null) return Result<OficioDto>.Fallar("El oficio no tiene documento vigente.");

        vigente.Estado = EstadoDocumentoOficio.Retirada;
        oficio.Bitacora.Add(OficioBitacora.Crear(id, usuario, "DocumentoRetirado",
            $"Retirada la versión {vigente.Version} ({vigente.NombreOriginal}); queda en el histórico",
            time.GetUtcNow().UtcDateTime));
        await uow.GuardarCambiosAsync();

        var ficha = await oficios.ObtenerConDetallesAsync(id);
        return Result<OficioDto>.Ok(Mapear(ficha!));
    }

    /// <summary>Descarga una versión concreta del repositorio (queda registrada en la bitácora).</summary>
    public async Task<Result<(byte[] Contenido, string NombreOriginal, string Hash)>> DescargarDocumentoAsync(Guid oficioId, Guid documentoId, bool registrarBitacora = true)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(oficioId);
        if (oficio is null) return Result<(byte[], string, string)>.Fallar("Oficio no encontrado.");
        var documento = oficio.Documentos.FirstOrDefault(d => d.Id == documentoId);
        if (documento is null) return Result<(byte[], string, string)>.Fallar("Documento no encontrado.");

        byte[] contenido;
        try
        {
            contenido = await storage.LeerPorHashAsync(documento.RutaAlmacenada);
        }
        catch (FileNotFoundException)
        {
            return Result<(byte[], string, string)>.Fallar("El archivo físico no está disponible. Verifique la integridad.");
        }

        if (registrarBitacora)
        {
            RegistrarBitacora(oficio, "descarga", "DocumentoDescargado",
                $"Descargada la versión {documento.Version} ({documento.NombreOriginal})");
            await uow.GuardarCambiosAsync();
        }

        return Result<(byte[], string, string)>.Ok((contenido, documento.NombreOriginal, documento.HashSha256));
    }

    /// <summary>Recalcula el SHA-256 del archivo físico y lo compara con el registrado en la versión.</summary>
    public async Task<Result<(bool Integro, string HashActual)>> VerificarIntegridadAsync(Guid oficioId, Guid documentoId)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(oficioId);
        if (oficio is null) return Result<(bool, string)>.Fallar("Oficio no encontrado.");
        var documento = oficio.Documentos.FirstOrDefault(d => d.Id == documentoId);
        if (documento is null) return Result<(bool, string)>.Fallar("Documento no encontrado.");

        string hashActual;
        try
        {
            hashActual = await storage.HashFisicoAsync(documento.RutaAlmacenada);
        }
        catch (FileNotFoundException)
        {
            return Result<(bool, string)>.Ok((false, "ARCHIVO FALTANTE"));
        }

        var integro = string.Equals(hashActual, documento.HashSha256, StringComparison.OrdinalIgnoreCase);
        if (!integro)
        {
            RegistrarBitacora(oficio, "integridad", "IntegridadFallida",
                $"La versión {documento.Version} no coincide con su hash registrado");
            await uow.GuardarCambiosAsync();
        }
        return Result<(bool, string)>.Ok((integro, hashActual));
    }

    public async Task<IReadOnlyList<DocumentoOficioDto>> DocumentosAsync(Guid oficioId)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(oficioId);
        if (oficio is null) return [];
        return oficio.Documentos
            .OrderByDescending(d => d.Version)
            .Select(d => new DocumentoOficioDto(d.Id, d.Version, d.Estado.ToString(),
                d.EstadoFirma.ToString(), d.Firmante, d.NombreOriginal, d.HashSha256,
                d.TamanoBytes, d.SubidoPor, d.SubidoFecha))
            .ToList();
    }

    public async Task<IReadOnlyList<BitacoraOficioDto>> BitacoraAsync(Guid oficioId)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(oficioId);
        if (oficio is null) return [];
        return oficio.Bitacora
            .OrderByDescending(e => e.Fecha)
            .Select(e => new BitacoraOficioDto(e.Fecha, e.Usuario, e.Evento, e.Detalle))
            .ToList();
    }

    public async Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAdjuntoAsync(Guid id)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        var vigente = oficio?.Documentos.FirstOrDefault(d => d.Estado == EstadoDocumentoOficio.Vigente);
        if (vigente is null) return null;
        var (contenido, contentType) = await storage.LeerAsync(vigente.RutaAlmacenada);
        return (contenido, contentType, vigente.NombreOriginal);
    }

    // ── flujo de estados ────────────────────────────────────────────────────

    public async Task<Result> EnviarARevisionAsync(Guid id, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        // Repositorio documental: al salir de Elaboración el oficio debe tener documento
        if (!oficio.Documentos.Any(d => d.Estado == EstadoDocumentoOficio.Vigente))
            return Result.Fallar("El oficio debe tener un documento PDF antes de enviarse a revisión.");
        try { oficio.EnviarARevision(usuario, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        RegistrarBitacora(oficio, usuario, "EnviadoARevision", "Elaboración → En Revisión (documento sellado)");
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
        RegistrarBitacora(oficio, usuario, "RevisionAprobada", "En Revisión → Por Firmar" +
            (string.IsNullOrWhiteSpace(observaciones) ? "" : $": {observaciones.Trim()}"));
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
        RegistrarBitacora(oficio, usuario, "Devuelto", $"Devuelto a Elaboración: {observaciones.Trim()}");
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
        // Repositorio documental: al emitir, el documento vigente debe tener firma electrónica verificada
        var documento = oficio.Documentos.FirstOrDefault(d => d.Estado == EstadoDocumentoOficio.Vigente);
        if (documento is null)
            return Result.Fallar("El oficio no tiene documento vigente; no puede emitirse.");
        if (documento.EstadoFirma != EstadoFirmaPdf.FirmaVerificada)
        {
            // Re-verificar por si el archivo cambió en disco
            var integridad = await VerificarIntegridadAsync(id, documento.Id);
            if (!integridad.Exito || !integridad.Valor!.Integro)
                return Result.Fallar("El documento vigente no pasó la verificación de integridad; no puede emitirse.");
        }
        if (documento.EstadoFirma != EstadoFirmaPdf.FirmaVerificada)
            return Result.Fallar("El documento vigente no tiene firma electrónica verificada. " +
                "Sube una versión del PDF firmado electrónicamente antes de emitir el oficio.");
        try { oficio.Firmar(usuario, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        RegistrarBitacora(oficio, usuario, "FirmadoEmitido",
            $"Por Firmar → Emitido (documento v{documento.Version}, firma verificada{(documento.Firmante is null ? "" : $", firmante: {documento.Firmante}")})");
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
        RegistrarBitacora(oficio, usuario, "RespuestaRegistrada", "Emitido → Respondido");
        await uow.GuardarCambiosAsync();
        return Result.Ok();
    }

    public async Task<Result> AnularAsync(Guid id, string motivo, string usuario)
    {
        var oficio = await oficios.ObtenerConDetallesAsync(id);
        if (oficio is null) return Result.Fallar("Oficio no encontrado.");
        try { oficio.Anular(motivo, usuario, time.GetUtcNow().UtcDateTime); }
        catch (InvalidOperationException ex) { return Result.Fallar(ex.Message); }
        RegistrarBitacora(oficio, usuario, "Anulado", $"Anulado: {motivo.Trim()}");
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

    /// <summary>
    /// Sincroniza la lista de participantes del oficio con el input. El campo
    /// Destinatario (resumen de compatibilidad para filtros/export) toma el nombre
    /// del primer destinatario, o el valor del input si no hay lista.
    /// </summary>
    private static void SincronizarParticipantes(Oficio oficio, OficioInput input)
    {
        var remitentes = input.Remitentes?
            .Where(p => !string.IsNullOrWhiteSpace(p.Nombre))
            .Select((p, i) => new OficioParticipante
            {
                Rol = RolOficioParticipante.Remitente,
                Nombre = p.Nombre.Trim(),
                Email = Truncar(p.Email, 320),
                Orden = i + 1
            }).ToList() ?? [];

        var destinatarios = input.Destinatarios?
            .Where(p => !string.IsNullOrWhiteSpace(p.Nombre))
            .Select((p, i) => new OficioParticipante
            {
                Rol = RolOficioParticipante.Destinatario,
                Nombre = p.Nombre.Trim(),
                Email = Truncar(p.Email, 320),
                Orden = i + 1
            }).ToList() ?? [];

        if (remitentes.Count > 0 || destinatarios.Count > 0)
        {
            oficio.Participantes.Clear();
            oficio.Participantes.AddRange(remitentes);
            oficio.Participantes.AddRange(destinatarios);
            if (destinatarios.Count > 0)
                oficio.Destinatario = destinatarios[0].Nombre;
        }
        else if (string.IsNullOrWhiteSpace(oficio.Destinatario) && !string.IsNullOrWhiteSpace(input.Destinatario))
        {
            oficio.Destinatario = input.Destinatario?.Trim() ?? "";
        }
    }

    private void RegistrarBitacora(Oficio oficio, string usuario, string evento, string detalle)
    {
        var entrada = OficioBitacora.Crear(oficio.Id, usuario, evento, detalle, time.GetUtcNow().UtcDateTime);
        entrada.Vincular(oficio);
        oficio.Bitacora.Add(entrada);
        oficios.AgregarBitacora(entrada); // Added explícito: nunca lo trata como Modified
    }



    private async Task<string?> ValidarAsync(OficioInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Asunto)) return "El asunto es obligatorio.";
        if (input.Asunto.Trim().Length > 300) return "El asunto no puede exceder 300 caracteres.";
        // Destinatario: el campo resumen o al menos un destinatario de la lista
        var hayDestinatario = !string.IsNullOrWhiteSpace(input.Destinatario)
            || input.Destinatarios?.Any(d => !string.IsNullOrWhiteSpace(d.Nombre)) == true;
        if (!hayDestinatario) return "Debe registrar al menos un destinatario.";
        if (input.Destinatario is { } dest && dest.Trim().Length > 300)
            return "El destinatario no puede exceder 300 caracteres.";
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
        o.CreadoPor ?? "", o.RevisadoPor, o.RevisadoFecha, o.ObservacionesRevision,
        o.FirmadoPor, o.FirmadoFecha, o.EmitidoPor, o.EmitidoFecha,
        o.MotivoAnulacion,
        o.Documentos.Any(d => d.Estado == EstadoDocumentoOficio.Vigente),
        o.Documentos.FirstOrDefault(d => d.Estado == EstadoDocumentoOficio.Vigente)?.Version,
        o.Documentos.FirstOrDefault(d => d.Estado == EstadoDocumentoOficio.Vigente)?.EstadoFirma.ToString(),
        o.Documentos.FirstOrDefault(d => d.Estado == EstadoDocumentoOficio.Vigente)?.Firmante,
        o.Participantes.Where(p => p.Rol == RolOficioParticipante.Remitente)
            .OrderBy(p => p.Orden).Select(p => new ParticipanteDto(p.Nombre, p.Email, p.Orden)).ToList(),
        o.Participantes.Where(p => p.Rol == RolOficioParticipante.Destinatario)
            .OrderBy(p => p.Orden).Select(p => new ParticipanteDto(p.Nombre, p.Email, p.Orden)).ToList(),
        Vencido: o.EstaVencido(DateTime.Today), PorVencer: o.PorVencer(DateTime.Today, 7),
        EsEditable: o.Estado == EstadoOficio.Elaboracion);
}
