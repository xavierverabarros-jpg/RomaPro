using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Application.Modules.Oficios.Dtos;

public record OficioDto(Guid Id, string Codigo, int SerieId, string Serie, int TipoOficioId, string Tipo,
    string Direccion, string Estado, string Asunto, string Destinatario, string? Dependencia,
    DateTime FechaOficio, Guid? RespondeAOficioId, string? RespondeACodigo,
    Guid? ResponsableRespuestaId, string? ResponsableRespuesta, DateTime? PlazoRespuesta,
    DateTime? RespondidaFecha, string? ResumenRespuesta,
    string CreadoPorNombre, string? RevisadoPor, DateTime? RevisadoFecha, string? ObservacionesRevision,
    string? FirmadoPor, DateTime? FirmadoFecha, string? EmitidoPor, DateTime? EmitidoFecha,
    string? MotivoAnulacion,
    // Repositorio documental: resumen del documento vigente
    bool TieneDocumento, int? DocumentoVersion, string? DocumentoFirma, string? DocumentoFirmante,
    IReadOnlyList<ParticipanteDto> Remitentes,
    IReadOnlyList<ParticipanteDto> Destinatarios,
    bool Vencido, bool PorVencer, bool EsEditable);

public record ParticipanteDto(string Nombre, string? Email, int Orden);

public record OficioInput(int SerieId, int TipoOficioId, DireccionOficio Direccion, string Asunto,
    string? Destinatario, string? Dependencia, DateTime FechaOficio, Guid? RespondeAOficioId,
    Guid? ResponsableRespuestaId, DateTime? PlazoRespuesta,
    List<ParticipanteInput>? Remitentes = null,
    List<ParticipanteInput>? Destinatarios = null);

/// <summary>Participante del oficio (remitente o destinatario) desde el formulario.</summary>
public record ParticipanteInput(string Nombre, string? Email);

/// <summary>Versión de documento del repositorio (repositorio documental de oficios).</summary>
public record DocumentoOficioDto(Guid Id, int Version, string Estado, string EstadoFirma, string? Firmante,
    string NombreOriginal, string HashSha256, long TamanoBytes, string SubidoPor, DateTime SubidoFecha);

/// <summary>Evento de la bitácora de seguimiento.</summary>
public record BitacoraOficioDto(DateTime Fecha, string Usuario, string Evento, string Detalle);

public record OficioFiltro(string? Texto, int? SerieId, int? TipoOficioId, DireccionOficio? Direccion,
    EstadoOficio? Estado, Guid? ResponsableId, DateTime? Desde, DateTime? Hasta);

public record SerieDto(int Id, string Nombre, string Prefijo, int UltimoNumero);

public record TipoOficioDto(int Id, string Nombre);
