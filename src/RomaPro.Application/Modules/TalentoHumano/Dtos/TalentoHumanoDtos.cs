using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Dtos;

public record EmpleadoDto(
    Guid Id, string Codigo, string Nombres, string Apellidos, string NombreCompleto,
    string DocumentoIdentidad, DateTime FechaNacimiento, DateTime FechaIngreso,
    int AreaId, string Area, int CargoId, string Cargo,
    Guid? JefeId, string? JefeNombre, string? Telefono, string? Notas,
    string Estado, string? UsuarioEmail);

public record EmpleadoInput(
    string Nombres, string Apellidos, string DocumentoIdentidad,
    DateTime FechaNacimiento, DateTime FechaIngreso,
    int AreaId, int CargoId, Guid? JefeId,
    string? Telefono, string? Notas, string? UsuarioId);

public record EmpleadoFiltro(string? Texto, int? AreaId, int? CargoId, EstadoEmpleado? Estado);

public record ContratoDto(
    Guid Id, Guid EmpleadoId, string TipoContrato, DateTime FechaInicio,
    DateTime? FechaFin, decimal Salario, string Estado,
    string? NombreArchivo, bool EstaVencido, bool PorVencer);

public record ContratoInput(int TipoContratoId, DateTime FechaInicio, DateTime? FechaFin, decimal Salario);

public record DocumentoEmpleadoDto(
    Guid Id, Guid EmpleadoId, string TipoDocumento, string NombreArchivo, long TamanoBytes,
    DateTime? FechaEmision, DateTime? FechaVencimiento, bool EstaVencido, bool PorVencer,
    string? Observaciones);

public record SolicitudAusenciaDto(
    Guid Id, Guid EmpleadoId, int TipoAusenciaId, string EmpleadoNombre, string TipoAusencia,
    DateTime FechaInicio, DateTime FechaFin, int DiasCalendario, string Estado,
    string? Motivo, string? AprobadaPorJefaturaPor, DateTime? AprobadaPorJefaturaFecha,
    string? AprobadaPorRrhhPor, DateTime? AprobadaPorRrhhFecha,
    string? MotivoRechazo, bool EsVacaciones);

public record SolicitudAusenciaInput(int TipoAusenciaId, DateTime FechaInicio, DateTime FechaFin, string? Motivo);

public record SaldoVacacionesDto(int DiasPorAno, int Devengado, int Usado, int Disponible, int PendientesAprobacion);

public record AlertaDto(string Tipo, string Titulo, string EmpleadoNombre,
    DateTime? FechaVence, int DiasRestantes, Guid ReferenciaId, Guid EmpleadoId, bool Vencido);
