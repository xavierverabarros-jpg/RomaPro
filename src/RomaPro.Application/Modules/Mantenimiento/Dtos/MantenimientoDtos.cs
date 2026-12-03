using RomaPro.Domain.Entities.Mantenimiento;

namespace RomaPro.Application.Modules.Mantenimiento.Dtos;

public record ActivoDto(
    Guid Id, string Codigo, string Nombre, int CategoriaId, string Categoria,
    string UbicacionFisica, string Criticidad, string Estado, DateTime? FechaCompra,
    decimal? CostoCompra, string? Fabricante, string? Modelo, string? NumeroSerie,
    Guid? ResponsableEmpleadoId, string? Responsable, string? Notas, bool Visible,
    int OrdenesAbiertas);

public record ActivoInput(string Nombre, int CategoriaId, string UbicacionFisica,
    CriticidadActivo Criticidad, DateTime? FechaCompra, decimal? CostoCompra,
    string? Fabricante, string? Modelo, string? NumeroSerie, Guid? ResponsableEmpleadoId, string? Notas);

public record ActivoFiltro(string? Texto, int? CategoriaId, CriticidadActivo? Criticidad,
    EstadoActivo? Estado, bool? Visible);

public record OrdenTrabajoDto(
    Guid Id, string Codigo, Guid ActivoId, string ActivoCodigo, string ActivoNombre,
    string Tipo, string Titulo, string? Descripcion, string Prioridad, string Estado,
    Guid? TecnicoAsignadoId, string? Tecnico, Guid? PlanPreventivoId, string? Plan,
    DateTime? FechaProgramada, DateTime? IniciadaFecha, DateTime? CompletadaFecha,
    decimal HorasTrabajo, decimal CostoExterno, decimal CostoRepuestos,
    string? MotivoCancelacion, bool ConsumoRegistrado, bool AceptaRepuestos,
    IReadOnlyList<OrdenRepuestoDto> Repuestos);

public record OrdenRepuestoDto(Guid Id, Guid ArticuloId, string Articulo, Guid BodegaId, string Bodega,
    decimal Cantidad, decimal StockDisponible);

public record OrdenRepuestoInput(Guid ArticuloId, Guid BodegaId, decimal Cantidad);

public record OrdenTrabajoInput(Guid ActivoId, TipoOrdenTrabajo Tipo, string Titulo, string? Descripcion,
    PrioridadOrden Prioridad, Guid? TecnicoAsignadoId, DateTime? FechaProgramada);

public record OrdenFiltro(string? Texto, Guid? ActivoId, TipoOrdenTrabajo? Tipo,
    EstadoOrdenTrabajo? Estado, PrioridadOrden? Prioridad, Guid? TecnicoAsignadoId,
    DateTime? Desde, DateTime? Hasta);

public record CompletarOrdenInput(decimal HorasTrabajo, decimal CostoExterno);

public record PlanDto(Guid Id, string Nombre, Guid ActivoId, string ActivoCodigo, string ActivoNombre,
    string FrecuenciaTipo, int FrecuenciaValor, string TituloPlantilla, string? DescripcionTrabajo,
    string PrioridadDefault, DateTime ProximaGeneracion, bool Vigente, DateTime? UltimaGeneracion);

public record PlanInput(string Nombre, Guid ActivoId, FrecuenciaPlan FrecuenciaTipo, int FrecuenciaValor,
    string TituloPlantilla, string? DescripcionTrabajo, PrioridadOrden PrioridadDefault, DateTime ProximaGeneracion);

public record IndicadoresDto(int OrdenesProgramadas, int OrdenesCompletadasATiempo, decimal? CumplimientoPlan,
    decimal? MttrHoras, decimal? DisponibilidadPromedio, int OrdenesAbiertas, int OrdenesVencidas);

public record CostoActivoDto(Guid ActivoId, string Codigo, string Nombre, decimal CostoRepuestos,
    decimal CostoExterno, decimal CostoTotal, int OrdenesCompletadas, decimal HorasTotales);
