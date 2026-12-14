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
