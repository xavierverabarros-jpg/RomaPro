using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Notificaciones;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> b)
    {
        b.ToTable("Notificaciones");
        // UsuarioDestinoId referencia AspNetUsers (string); sin navegación para no
        // acoplar la entidad de negocio al IdentityDbContext.
        b.Property(n => n.UsuarioDestinoId).HasMaxLength(450).IsRequired();
        b.Property(n => n.Titulo).HasMaxLength(200).IsRequired();
        b.Property(n => n.Mensaje).HasMaxLength(1000);
        b.Property(n => n.Url).HasMaxLength(300);

        b.HasIndex(n => new { n.UsuarioDestinoId, n.Leida });
        b.HasIndex(n => new { n.UsuarioDestinoId, n.FechaCreacion });
    }
}

public class EnvioEmailConfiguration : IEntityTypeConfiguration<EnvioEmail>
{
    public void Configure(EntityTypeBuilder<EnvioEmail> b)
    {
        b.ToTable("EnviosEmail");
        b.Property(e => e.DestinatarioEmail).HasMaxLength(256).IsRequired();
        b.Property(e => e.DestinatarioNombre).HasMaxLength(256);
        b.Property(e => e.Asunto).HasMaxLength(250).IsRequired();
        b.Property(e => e.Cuerpo).HasMaxLength(8000).IsRequired();
        b.Property(e => e.UltimoError).HasMaxLength(1000);

        b.HasIndex(e => new { e.Estado, e.ProximoIntento });
        b.HasIndex(e => e.FechaCreacion);
        b.HasIndex(e => e.NotificacionId);
        // El cuerpo con plantilla HTML puede exceder 8000 chars en casos extremos:
        // NVARCHAR(MAX) explícito para no truncar.
        b.Property(e => e.Cuerpo).HasColumnType("nvarchar(max)");
    }
}
