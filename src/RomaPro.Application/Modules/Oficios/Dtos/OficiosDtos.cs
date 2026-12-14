using RomaPro.Domain.Entities.Oficios;

namespace RomaPro.Application.Modules.Oficios.Dtos;

public record OficioDto(Guid Id, string Codigo, int SerieId, string Serie, int TipoOficioId, string Tipo,
    string Direccion, string Estado, string Asunto, string Destinatario, string? Dependencia,
    DateTime FechaOficio, Guid? RespondeAOficioId, string? RespondeACodigo,
    Guid? ResponsableRespuestaId, string? ResponsableRespuesta, DateTime? PlazoRespuesta,
    DateTime? RespondidaFecha, string? ResumenRespuesta,
    string CreadoPorNombre, string? RevisadoPor, DateTime? RevisadoFecha, string? ObservacionesRevision,
    string? FirmadoPor, DateTime? FirmadoFecha, string? EmitidoPor, DateTime? EmitidoFecha,
    string? MotivoAnulacion, string? NombreArchivo, long TamanoBytes,
    bool Vencido, bool PorVencer, bool EsEditable);

public record OficioInput(int SerieId, int TipoOficioId, DireccionOficio Direccion, string Asunto,
    string Destinatario, string? Dependencia, DateTime FechaOficio, Guid? RespondeAOficioId,
    Guid? ResponsableRespuestaId, DateTime? PlazoRespuesta);

public record OficioFiltro(string? Texto, int? SerieId, int? TipoOficioId, DireccionOficio? Direccion,
    EstadoOficio? Estado, Guid? ResponsableId, DateTime? Desde, DateTime? Hasta);

public record SerieDto(int Id, string Nombre, string Prefijo, int UltimoNumero);

public record TipoOficioDto(int Id, string Nombre);
