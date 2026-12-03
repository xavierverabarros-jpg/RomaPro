using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Domain.Entities.Mantenimiento;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class CategoriaActivoConfiguration : IEntityTypeConfiguration<CategoriaActivo>
{
    public void Configure(EntityTypeBuilder<CategoriaActivo> b)
    {
        b.ToTable("CategoriasActivo");
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class ActivoConfiguration : IEntityTypeConfiguration<Activo>
{
    public void Configure(EntityTypeBuilder<Activo> b)
    {
        b.ToTable("Activos");
        b.Property(a => a.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(a => a.Codigo).IsUnique();
        b.Property(a => a.Nombre).HasMaxLength(200).IsRequired();
        b.Property(a => a.UbicacionFisica).HasMaxLength(200).IsRequired();
        b.Property(a => a.Fabricante).HasMaxLength(100);
        b.Property(a => a.Modelo).HasMaxLength(100);
        b.Property(a => a.NumeroSerie).HasMaxLength(100);
        b.Property(a => a.Notas).HasMaxLength(1000);
        b.Property(a => a.CostoCompra).HasColumnType("decimal(18,2)");

        b.HasOne(a => a.Categoria).WithMany().HasForeignKey(a => a.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(a => a.Responsable).WithMany()
            .HasForeignKey(a => a.ResponsableEmpleadoId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(a => new { a.CategoriaId, a.VisibleEnCatalogo });
        b.HasIndex(a => a.Estado);
        b.HasIndex(a => a.ResponsableEmpleadoId);

        b.HasMany(a => a.OrdenesTrabajo).WithOne(o => o.Activo).HasForeignKey(o => o.ActivoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(a => a.Planes).WithOne(p => p.Activo).HasForeignKey(p => p.ActivoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrdenDeTrabajoConfiguration : IEntityTypeConfiguration<OrdenDeTrabajo>
{
    public void Configure(EntityTypeBuilder<OrdenDeTrabajo> b)
    {
        b.ToTable("OrdenesTrabajo");
        b.Property(o => o.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(o => o.Codigo).IsUnique();
        b.Property(o => o.Titulo).HasMaxLength(200).IsRequired();
        b.Property(o => o.Descripcion).HasMaxLength(2000);
        b.Property(o => o.MotivoCancelacion).HasMaxLength(500);
        b.Property(o => o.HorasTrabajo).HasColumnType("decimal(18,2)");
        b.Property(o => o.CostoExterno).HasColumnType("decimal(18,2)");
        b.Property(o => o.CostoRepuestos).HasColumnType("decimal(18,2)");
        b.Property(o => o.IniciadaPor).HasMaxLength(256);
        b.Property(o => o.CompletadaPor).HasMaxLength(256);
        b.Property(o => o.CanceladaPor).HasMaxLength(256);

        b.HasOne(o => o.Activo).WithMany(a => a.OrdenesTrabajo).HasForeignKey(o => o.ActivoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.TecnicoAsignado).WithMany().HasForeignKey(o => o.TecnicoAsignadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.PlanPreventivo).WithMany().HasForeignKey(o => o.PlanPreventivoId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(o => new { o.ActivoId, o.Estado });
        b.HasIndex(o => new { o.Estado, o.FechaProgramada });
        b.HasIndex(o => o.CompletadaFecha);
        b.HasIndex(o => o.PlanPreventivoId);

        b.HasMany(o => o.Repuestos).WithOne(r => r.OrdenTrabajo).HasForeignKey(r => r.OrdenTrabajoId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrdenTrabajoRepuestoConfiguration : IEntityTypeConfiguration<OrdenTrabajoRepuesto>
{
    public void Configure(EntityTypeBuilder<OrdenTrabajoRepuesto> b)
    {
        b.ToTable("OrdenesTrabajoRepuestos");
        b.Property(r => r.Cantidad).HasColumnType("decimal(18,2)");
        b.HasOne(r => r.Articulo).WithMany().HasForeignKey(r => r.ArticuloId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(r => r.Bodega).WithMany().HasForeignKey(r => r.BodegaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(r => new { r.ArticuloId, r.BodegaId });
    }
}

public class PlanPreventivoConfiguration : IEntityTypeConfiguration<PlanPreventivo>
{
    public void Configure(EntityTypeBuilder<PlanPreventivo> b)
    {
        b.ToTable("PlanesPreventivos");
        b.Property(p => p.Nombre).HasMaxLength(200).IsRequired();
        b.HasIndex(p => p.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(p => p.TituloPlantilla).HasMaxLength(200).IsRequired();
        b.Property(p => p.DescripcionTrabajo).HasMaxLength(2000);
        b.HasIndex(p => new { p.Vigente, p.ProximaGeneracion });
    }
}
