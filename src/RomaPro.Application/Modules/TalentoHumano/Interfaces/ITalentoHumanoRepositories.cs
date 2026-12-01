using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Application.Modules.TalentoHumano.Dtos;

namespace RomaPro.Application.Modules.TalentoHumano.Interfaces;

public interface IEmpleadoRepository
{
    Task<(IReadOnlyList<Empleado> Items, int Total)> BuscarAsync(EmpleadoFiltro filtro, int pagina, int tamanoPagina);
    Task<Empleado?> ObtenerFichaAsync(Guid id);
    /// <summary>Clave del autoservicio: empleado vivo del usuario autenticado.</summary>
    Task<Empleado?> ObtenerPorUsuarioAsync(string usuarioId);
    Task<string> SiguienteCodigoAsync();
    /// <summary>Empleados vivos con JefeId == jefeId (equipo a cargo).</summary>
    Task<IReadOnlyList<Empleado>> ObtenerEquipoAsync(Guid jefeId);
    Task<IReadOnlyList<Empleado>> PorContratoPorVencerAsync(int dias);
    /// <summary>Usuarios (id, email) SIN empleado vivo, para vincular al crear.</summary>
    Task<IReadOnlyList<(string UsuarioId, string Email)>> UsuariosSinEmpleadoAsync();
}

public interface IDocumentoEmpleadoRepository
{
    Task<IReadOnlyList<DocumentoEmpleado>> PorVencerAsync(int dias);
}

public interface ISolicitudAusenciaRepository
{
    Task<SolicitudAusencia?> ObtenerConDetallesAsync(Guid id);
    Task<(IReadOnlyList<SolicitudAusencia> Items, int Total)> BuscarPorEmpleadoAsync(Guid empleadoId, int pagina, int tamanoPagina);
    Task<IReadOnlyList<SolicitudAusencia>> PendientesDeJefaturaAsync(Guid jefeId);
    Task<IReadOnlyList<SolicitudAusencia>> PendientesDeRrhhAsync();
    Task<(IReadOnlyList<SolicitudAusencia> Items, int Total)> HistorialAsync(Guid? empleadoId, int pagina, int tamanoPagina);
    Task<int> DiasVacacionesAprobadosEnAnoAsync(Guid empleadoId, int ano);
    /// <summary>¿Existe otra solicitud Pendiente/AprobadaPorJefatura/Aprobada que se solape?</summary>
    Task<bool> TieneSolapamientoAsync(Guid empleadoId, DateTime inicio, DateTime fin, Guid? excluirId);
    /// <summary>Solicitudes Pendiente/AprobadaPorJefatura (para saldo "comprometido").</summary>
    Task<int> DiasVacacionesEnTramiteAsync(Guid empleadoId, int ano);
}
