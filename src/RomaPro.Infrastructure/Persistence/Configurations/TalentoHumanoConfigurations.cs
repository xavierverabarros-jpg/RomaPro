using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.TalentoHumano;
using RomaPro.Infrastructure.Persistence;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class AreaConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> b)
    {
        b.ToTable("Areas");
        b.Property(a => a.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(a => a.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(a => a.Descripcion).HasMaxLength(200);
        b.HasOne(a => a.Padre).WithMany().HasForeignKey(a => a.PadreId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CargoConfiguration : IEntityTypeConfiguration<Cargo>
{
    public void Configure(EntityTypeBuilder<Cargo> b)
    {
        b.ToTable("Cargos");
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(c => c.Descripcion).HasMaxLength(200);
    }
}

public class TipoContratoConfiguration : IEntityTypeConfiguration<TipoContrato>
{
    public void Configure(EntityTypeBuilder<TipoContrato> b)
    {
        b.ToTable("TiposContrato");
        b.Property(t => t.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class TipoDocumentoEmpleadoConfiguration : IEntityTypeConfiguration<TipoDocumentoEmpleado>
{
    public void Configure(EntityTypeBuilder<TipoDocumentoEmpleado> b)
    {
        b.ToTable("TiposDocumentoEmpleado");
        b.Property(t => t.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class TipoAusenciaConfiguration : IEntityTypeConfiguration<TipoAusencia>
{
    public void Configure(EntityTypeBuilder<TipoAusencia> b)
    {
        b.ToTable("TiposAusencia");
        b.Property(t => t.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class ConfiguracionTalentoConfiguration : IEntityTypeConfiguration<ConfiguracionTalento>
{
    public void Configure(EntityTypeBuilder<ConfiguracionTalento> b)
    {
        b.ToTable("ConfiguracionesTalento");
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class EmpleadoConfiguration : IEntityTypeConfiguration<Empleado>
{
    public void Configure(EntityTypeBuilder<Empleado> b)
    {
        b.ToTable("Empleados");
        b.Property(e => e.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(e => e.Codigo).IsUnique();
        b.Property(e => e.UsuarioId).HasMaxLength(450).IsRequired();
        // Un usuario = un empleado vivo
        b.HasIndex(e => e.UsuarioId).IsUnique().HasFilter("Anulado = 0");
        b.Property(e => e.Nombres).HasMaxLength(100).IsRequired();
        b.Property(e => e.Apellidos).HasMaxLength(100).IsRequired();
        b.Property(e => e.DocumentoIdentidad).HasMaxLength(30).IsRequired();
        b.HasIndex(e => e.DocumentoIdentidad).IsUnique().HasFilter("Anulado = 0");
        b.Property(e => e.Telefono).HasMaxLength(30);
        b.Property(e => e.Notas).HasMaxLength(1000);

        // FK real a Identity sin navegación en Domain (integridad referencial, Domain limpio)
        b.HasOne<ApplicationUser>().WithMany()
            .HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(e => e.Area).WithMany().HasForeignKey(e => e.AreaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(e => e.Cargo).WithMany().HasForeignKey(e => e.CargoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(e => e.Jefe).WithMany().HasForeignKey(e => e.JefeId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(e => e.Contratos).WithOne(c => c.Empleado).HasForeignKey(c => c.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(e => e.Documentos).WithOne(d => d.Empleado).HasForeignKey(d => d.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(e => e.SolicitudesAusencia).WithOne(s => s.Empleado).HasForeignKey(s => s.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ContratoConfiguration : IEntityTypeConfiguration<Contrato>
{
    public void Configure(EntityTypeBuilder<Contrato> b)
    {
        b.ToTable("Contratos");
        b.Property(c => c.NombreArchivo).HasMaxLength(260);
        b.Property(c => c.RutaAlmacenada).HasMaxLength(300);
        b.Property(c => c.Salario).HasColumnType("decimal(18,2)");
        b.HasOne(c => c.TipoContrato).WithMany().HasForeignKey(c => c.TipoContratoId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(c => new { c.EmpleadoId, c.Estado });
        b.HasIndex(c => c.FechaFin);
    }
}

public class DocumentoEmpleadoConfiguration : IEntityTypeConfiguration<DocumentoEmpleado>
{
    public void Configure(EntityTypeBuilder<DocumentoEmpleado> b)
    {
        b.ToTable("DocumentosEmpleado");
        b.Property(d => d.NombreArchivo).HasMaxLength(260).IsRequired();
        b.Property(d => d.RutaAlmacenada).HasMaxLength(300).IsRequired();
        b.Property(d => d.Observaciones).HasMaxLength(500);
        b.HasOne(d => d.TipoDocumento).WithMany().HasForeignKey(d => d.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(d => new { d.EmpleadoId, d.TipoDocumentoId });
        b.HasIndex(d => d.FechaVencimiento);
    }
}

public class SolicitudAusenciaConfiguration : IEntityTypeConfiguration<SolicitudAusencia>
{
    public void Configure(EntityTypeBuilder<SolicitudAusencia> b)
    {
        b.ToTable("SolicitudesAusencia");
        b.Property(s => s.Motivo).HasMaxLength(500);
        b.Property(s => s.ObservacionesAprobador).HasMaxLength(500);
        b.Property(s => s.MotivoRechazo).HasMaxLength(500);
        b.Property(s => s.AprobadaPorJefaturaPor).HasMaxLength(256);
        b.Property(s => s.AprobadaPorRrhhPor).HasMaxLength(256);
        b.HasOne(s => s.TipoAusencia).WithMany().HasForeignKey(s => s.TipoAusenciaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(s => new { s.EmpleadoId, s.Estado });
        b.HasIndex(s => new { s.EmpleadoId, s.FechaInicio });
    }
}
