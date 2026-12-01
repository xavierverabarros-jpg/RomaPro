using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Application.Modules.Asociados.Dtos;

public record AsociadoDto(
    Guid Id, string Codigo, string RazonSocial, string? NombreComercial,
    string IdentificacionFiscal, string TipoPersona, string Estado,
    string? Telefono, string? Email, string? Direccion, string? Ciudad, string? Pais,
    DateTime FechaRegistro, IReadOnlyList<string> Tipos);

public record AsociadoInput(
    string RazonSocial, string? NombreComercial, string IdentificacionFiscal,
    TipoPersona TipoPersona, IReadOnlyList<int> TiposAsociadoIds,
    string? Telefono, string? Email, string? Direccion, string? Ciudad, string? Pais, string? Notas);

public record AsociadoFiltro(string? Texto, int? TipoAsociadoId, EstadoAsociado? Estado);

public record DocumentoDto(
    Guid Id, string TipoDocumento, string NombreArchivo, long TamanoBytes,
    DateTime? FechaEmision, DateTime? FechaVencimiento, bool Verificado,
    bool EstaVencido, bool PorVencer, string? Observaciones);

public record ContactoDto(Guid Id, string Nombre, string? Cargo, string? Telefono, string? Email, bool EsPrincipal);

public record ContactoInput(string Nombre, string? Cargo, string? Telefono, string? Email, bool EsPrincipal);

public record InteraccionDto(Guid Id, DateTime Fecha, string Tipo, string Resumen, string? ContactoNombre, string RegistradaPor);

public record InteraccionInput(DateTime Fecha, TipoInteraccion Tipo, Guid? ContactoId, string Resumen);

public record EvaluacionDto(Guid Id, int Anio, int Mes, int Cumplimiento, int Calidad, int Plazos, decimal Promedio, string? Comentarios, string EvaluadoPor);

public record EvaluacionInput(int Anio, int Mes, int Cumplimiento, int Calidad, int Plazos, string? Comentarios);

public record HomologacionItemDto(Guid Id, string Descripcion, bool Obligatorio, bool Cumplido, Guid? DocumentoAsociadoId, string? Observaciones);

public record HomologacionDto(
    Guid Id, string Plantilla, string Estado, DateTime FechaInicio, DateTime? FechaCierre,
    string? ResueltaPor, string? Observaciones, IReadOnlyList<HomologacionItemDto> Items);
