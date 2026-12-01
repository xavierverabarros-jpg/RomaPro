using RomaPro.Application.Common;
using RomaPro.Application.Modules.TalentoHumano.Dtos;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Application.Modules.TalentoHumano.Interfaces;

public interface IEmpleadoService
{
    Task<PagedResult<EmpleadoDto>> BuscarAsync(EmpleadoFiltro filtro, int pagina, int tamanoPagina);
    Task<EmpleadoDto?> ObtenerAsync(Guid id);
    Task<Result<EmpleadoDto>> CrearAsync(EmpleadoInput input, string creadoPor);
    Task<Result<EmpleadoDto>> EditarAsync(Guid id, EmpleadoInput input);
    Task<Result> AnularAsync(Guid id);
    Task<Result> CambiarEstadoAsync(Guid id, EstadoEmpleado nuevoEstado);
    /// <summary>Autoservicio: ficha del empleado vinculado al usuario (null si no tiene expediente).</summary>
    Task<EmpleadoDto?> ObtenerMiFichaAsync(string usuarioId);
    Task<IReadOnlyList<(string UsuarioId, string Email)>> UsuariosDisponiblesParaVincularAsync();
}

public interface IContratoService
{
    Task<IReadOnlyList<ContratoDto>> ListarPorEmpleadoAsync(Guid empleadoId);
    Task<IReadOnlyList<ContratoDto>> PorVencerAsync(int dias);
    Task<Result<ContratoDto>> CrearAsync(Guid empleadoId, ContratoInput input, Stream? archivo, string? nombreArchivo);
    Task<Result> EditarAsync(Guid contratoId, ContratoInput input);
    Task<Result> FinalizarAsync(Guid contratoId);
    Task<Result> AnularAsync(Guid contratoId);
    Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAsync(Guid contratoId);
}

public interface IDocumentoEmpleadoService
{
    Task<IReadOnlyList<DocumentoEmpleadoDto>> ListarPorEmpleadoAsync(Guid empleadoId);
    Task<IReadOnlyList<DocumentoEmpleadoDto>> PorVencerAsync(int dias);
    Task<Result<DocumentoEmpleadoDto>> CargarAsync(Guid empleadoId, int tipoDocumentoId, string nombreArchivo,
        Stream contenido, DateTime? fechaEmision, DateTime? fechaVencimiento, string? observaciones);
    Task<Result> EliminarAsync(Guid documentoId);
    Task<(byte[] Contenido, string ContentType, string NombreArchivo)?> DescargarAsync(Guid documentoId);
}

public interface ISolicitudAusenciaService
{
    Task<PagedResult<SolicitudAusenciaDto>> MisSolicitudesAsync(string usuarioId, int pagina, int tamanoPagina);
    Task<Result<SolicitudAusenciaDto>> CrearAsync(string usuarioId, SolicitudAusenciaInput input, bool enviarDirecto);
    Task<Result<SolicitudAusenciaDto>> EditarAsync(Guid solicitudId, string usuarioId, SolicitudAusenciaInput input);
    Task<Result> EnviarAsync(Guid solicitudId, string usuarioId);
    Task<Result> CancelarAsync(Guid solicitudId, string usuarioId);
    Task<IReadOnlyList<SolicitudAusenciaDto>> PendientesDeMiEquipoAsync(string usuarioId);
    Task<Result> AprobarComoJefaturaAsync(Guid solicitudId, string usuarioId, string? observaciones);
    Task<Result> RechazarComoJefaturaAsync(Guid solicitudId, string usuarioId, string motivo);
    Task<IReadOnlyList<SolicitudAusenciaDto>> PendientesRrhhAsync();
    Task<Result> AprobarComoRrhhAsync(Guid solicitudId, string usuarioId);
    Task<Result> RechazarComoRrhhAsync(Guid solicitudId, string usuarioId, string motivo);
    Task<PagedResult<SolicitudAusenciaDto>> HistorialAsync(Guid? empleadoId, int pagina, int tamanoPagina);
    Task<SaldoVacacionesDto> CalcularSaldoAsync(Guid empleadoId);
    Task<SaldoVacacionesDto?> CalcularMiSaldoAsync(string usuarioId);
}

public interface IAlertaTalentoService
{
    Task<IReadOnlyList<AlertaDto>> ObtenerAlertasAsync(int? dias = null);
}
