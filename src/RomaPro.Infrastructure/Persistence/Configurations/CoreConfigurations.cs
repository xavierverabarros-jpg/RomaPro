using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Core;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class PermisoConfiguration : IEntityTypeConfiguration<Permiso>
{
    public void Configure(EntityTypeBuilder<Permiso> b)
    {
        b.HasIndex(p => p.Codigo).IsUnique();
        b.Property(p => p.Codigo).HasMaxLength(100).IsRequired();
        b.Property(p => p.Modulo).HasMaxLength(50).IsRequired();
        b.Property(p => p.Pantalla).HasMaxLength(50).IsRequired();
        b.Property(p => p.Accion).HasMaxLength(50).IsRequired();
        b.Property(p => p.Descripcion).HasMaxLength(200);

        b.HasMany(p => p.Roles).WithOne(rp => rp.Permiso).HasForeignKey(r => r.PermisoId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RolPermisoConfiguration : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> b)
    {
        b.ToTable("RolesPermisos");
        b.HasKey(r => new { r.RolId, r.PermisoId });
        // RolId referencia AspNetRoles (ApplicationRole); sin navegación para no
        // duplicar la entidad rol del IdentityDbContext bajo otra tabla.
        b.Property(r => r.RolId).HasMaxLength(450);
    }
}

public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> b)
    {
        b.Property(m => m.Modulo).HasMaxLength(50).IsRequired();
        b.Property(m => m.Titulo).HasMaxLength(80).IsRequired();
        b.Property(m => m.Area).HasMaxLength(50);
        b.Property(m => m.Controlador).HasMaxLength(80).IsRequired();
        b.Property(m => m.Accion).HasMaxLength(80).IsRequired();
        b.Property(m => m.IconoCss).HasMaxLength(60);
        b.Property(m => m.PermisoRequerido).HasMaxLength(100).IsRequired();
        b.HasIndex(m => new { m.Modulo, m.Orden });
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditoriaLogs");
        b.Property(a => a.UsuarioId).HasMaxLength(450).IsRequired();
        b.Property(a => a.UsuarioNombre).HasMaxLength(256).IsRequired();
        b.Property(a => a.Ip).HasMaxLength(64);
        b.Property(a => a.Entidad).HasMaxLength(100).IsRequired();
        b.Property(a => a.EntidadId).HasMaxLength(64).IsRequired();
        b.Property(a => a.Accion).HasMaxLength(20).IsRequired();
        b.HasIndex(a => new { a.Entidad, a.EntidadId });
        b.HasIndex(a => a.FechaUtc);
    }
}
