using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RomaPro.Domain.Entities.Asociados;
using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.Notificaciones;
using RomaPro.Domain.Entities.Oficios;
using RomaPro.Domain.Entities.Core;

namespace RomaPro.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, AuditSaveChangesInterceptor auditoria)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolesPermisos => Set<RolPermiso>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<AuditLog> Auditoria => Set<AuditLog>();

    // Asociados
    public DbSet<Asociado> Asociados => Set<Asociado>();
    public DbSet<TipoAsociado> TiposAsociado => Set<TipoAsociado>();
    public DbSet<AsociadoTipo> AsociadosTipos => Set<AsociadoTipo>();
    public DbSet<TipoDocumento> TiposDocumento => Set<TipoDocumento>();
    public DbSet<DocumentoAsociado> DocumentosAsociado => Set<DocumentoAsociado>();
    public DbSet<ChecklistPlantilla> ChecklistPlantillas => Set<ChecklistPlantilla>();
    public DbSet<ChecklistPlantillaItem> ChecklistPlantillaItems => Set<ChecklistPlantillaItem>();
    public DbSet<Homologacion> Homologaciones => Set<Homologacion>();
    public DbSet<HomologacionItem> HomologacionItems => Set<HomologacionItem>();
    public DbSet<ContactoAsociado> ContactosAsociado => Set<ContactoAsociado>();
    public DbSet<Interaccion> Interacciones => Set<Interaccion>();
    public DbSet<EvaluacionProveedor> EvaluacionesProveedor => Set<EvaluacionProveedor>();

    // Talento Humano
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Cargo> Cargos => Set<Cargo>();
    public DbSet<TipoContrato> TiposContrato => Set<TipoContrato>();
    public DbSet<TipoDocumentoEmpleado> TiposDocumentoEmpleado => Set<TipoDocumentoEmpleado>();
    public DbSet<TipoAusencia> TiposAusencia => Set<TipoAusencia>();
    public DbSet<ConfiguracionTalento> ConfiguracionesTalento => Set<ConfiguracionTalento>();
    public DbSet<Contrato> Contratos => Set<Contrato>();
    public DbSet<DocumentoEmpleado> DocumentosEmpleado => Set<DocumentoEmpleado>();
    public DbSet<SolicitudAusencia> SolicitudesAusencia => Set<SolicitudAusencia>();

    // Compras
    public DbSet<ConfiguracionCompras> ConfiguracionesCompras => Set<ConfiguracionCompras>();
    public DbSet<Requisicion> Requisiciones => Set<Requisicion>();
    public DbSet<RequisicionItem> RequisicionesItems => Set<RequisicionItem>();
    public DbSet<OrdenDeCompra> OrdenesCompra => Set<OrdenDeCompra>();
    public DbSet<Cotizacion> Cotizaciones => Set<Cotizacion>();
    public DbSet<CotizacionDetalle> CotizacionesDetalles => Set<CotizacionDetalle>();
    public DbSet<RecepcionOC> RecepcionesOC => Set<RecepcionOC>();
    public DbSet<RecepcionOCLinea> RecepcionesOCLineas => Set<RecepcionOCLinea>();
    public DbSet<FacturaOC> FacturasOC => Set<FacturaOC>();

    // Inventarios
    public DbSet<Articulo> Articulos => Set<Articulo>();
    public DbSet<ArticuloCategoria> ArticulosCategorias => Set<ArticuloCategoria>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<Bodega> Bodegas => Set<Bodega>();
    public DbSet<BodegaUbicacion> BodegasUbicaciones => Set<BodegaUbicacion>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<KardexLinea> KardexLineas => Set<KardexLinea>();
    public DbSet<ConteoFisico> ConteosFisicos => Set<ConteoFisico>();
    public DbSet<ConteoFisicoLinea> ConteosFisicosLineas => Set<ConteoFisicoLinea>();

    // Mantenimiento
    public DbSet<Activo> Activos => Set<Activo>();
    public DbSet<CategoriaActivo> CategoriasActivo => Set<CategoriaActivo>();
    public DbSet<OrdenDeTrabajo> OrdenesTrabajo => Set<OrdenDeTrabajo>();
    public DbSet<OrdenTrabajoRepuesto> OrdenesTrabajoRepuestos => Set<OrdenTrabajoRepuesto>();
    public DbSet<PlanPreventivo> PlanesPreventivos => Set<PlanPreventivo>();

    // Notificaciones
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<EnvioEmail> EnviosEmail => Set<EnvioEmail>();

    // Oficios
    public DbSet<Oficio> Oficios => Set<Oficio>();
    public DbSet<SerieOficio> OficiosSeries => Set<SerieOficio>();
    public DbSet<TipoOficio> OficiosTipos => Set<TipoOficio>();
    public DbSet<OficioDocumento> OficiosDocumentos => Set<OficioDocumento>();
    public DbSet<OficioParticipante> OficiosParticipantes => Set<OficioParticipante>();
    public DbSet<OficioBitacora> OficiosBitacora => Set<OficioBitacora>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.AddInterceptors(auditoria);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Soft-delete global: toda consulta filtra entidades no anuladas.
        foreach (var entidad in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(Domain.Common.IBaseEntity).IsAssignableFrom(entidad.ClrType))
            {
                var parametro = Expression.Parameter(entidad.ClrType, "e");
                var cuerpo = Expression.Equal(
                    Expression.Property(parametro, nameof(Domain.Common.IBaseEntity.Anulado)),
                    Expression.Constant(false));
                modelBuilder.Entity(entidad.ClrType).HasQueryFilter(Expression.Lambda(cuerpo, parametro));
            }
        }
    }
}
