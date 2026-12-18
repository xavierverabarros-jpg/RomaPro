using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Oficios;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class SerieOficioConfiguration : IEntityTypeConfiguration<SerieOficio>
{
    public void Configure(EntityTypeBuilder<SerieOficio> b)
    {
        b.ToTable("OficiosSeries");
        b.Property(s => s.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(s => s.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(s => s.Prefijo).HasMaxLength(15).IsRequired();
    }
}

public class TipoOficioConfiguration : IEntityTypeConfiguration<TipoOficio>
{
    public void Configure(EntityTypeBuilder<TipoOficio> b)
    {
        b.ToTable("OficiosTipos");
        b.Property(t => t.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class OficioConfiguration : IEntityTypeConfiguration<Oficio>
{
    public void Configure(EntityTypeBuilder<Oficio> b)
    {
        b.ToTable("Oficios");
        b.Property(o => o.Codigo).HasMaxLength(30).IsRequired();
        b.HasIndex(o => o.Codigo).IsUnique();
        b.Property(o => o.Asunto).HasMaxLength(300).IsRequired();
        b.Property(o => o.Destinatario).HasMaxLength(300).IsRequired();
        b.Property(o => o.Dependencia).HasMaxLength(150);
        b.Property(o => o.ResumenRespuesta).HasMaxLength(2000);
        b.Property(o => o.ObservacionesRevision).HasMaxLength(2000);
        b.Property(o => o.MotivoAnulacion).HasMaxLength(500);
        b.Property(o => o.CreadoPor).HasMaxLength(256).IsRequired();
        b.Property(o => o.RevisadoPor).HasMaxLength(256);
        b.Property(o => o.FirmadoPor).HasMaxLength(256);
        b.Property(o => o.EmitidoPor).HasMaxLength(256);
        b.Property(o => o.AnuladoPor).HasMaxLength(256);

        b.HasOne(o => o.Serie).WithMany().HasForeignKey(o => o.SerieId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.TipoOficio).WithMany().HasForeignKey(o => o.TipoOficioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.ResponsableRespuesta).WithMany()
            .HasForeignKey(o => o.ResponsableRespuestaId).OnDelete(DeleteBehavior.Restrict);
        // Auto-referencia: respuesta encadenada (el oficio que responde apunta al original)
        b.HasOne(o => o.RespondeA).WithMany()
            .HasForeignKey(o => o.RespondeAOficioId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(o => new { o.Estado, o.PlazoRespuesta });
        b.HasIndex(o => new { o.Direccion, o.Estado });
        b.HasIndex(o => o.FechaOficio);
        b.HasIndex(o => o.ResponsableRespuestaId);
        b.HasIndex(o => o.RespondeAOficioId);
    }
}

public class OficioDocumentoConfiguration : IEntityTypeConfiguration<OficioDocumento>
{
    public void Configure(EntityTypeBuilder<OficioDocumento> b)
    {
        b.ToTable("OficiosDocumentos");
        b.Property(d => d.NombreOriginal).HasMaxLength(260).IsRequired();
        b.Property(d => d.RutaAlmacenada).HasMaxLength(200).IsRequired();
        b.Property(d => d.HashSha256).HasMaxLength(64).IsRequired();
        b.Property(d => d.Firmante).HasMaxLength(256);
        b.Property(d => d.SubidoPor).HasMaxLength(256).IsRequired();

        b.HasOne(d => d.Oficio).WithMany(o => o.Documentos)
            .HasForeignKey(d => d.OficioId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(d => new { d.OficioId, d.Version }).IsUnique();
        b.HasIndex(d => new { d.OficioId, d.Estado });
        b.HasIndex(d => d.HashSha256);
    }
}

public class OficioBitacoraConfiguration : IEntityTypeConfiguration<OficioBitacora>
{
    public void Configure(EntityTypeBuilder<OficioBitacora> b)
    {
        b.ToTable("OficiosBitacora");
        b.Property(e => e.Usuario).HasMaxLength(256).IsRequired();
        b.Property(e => e.Evento).HasMaxLength(50).IsRequired();
        b.Property(e => e.Detalle).HasMaxLength(1000).IsRequired();

        b.HasOne(e => e.Oficio).WithMany(o => o.Bitacora)
            .HasForeignKey(e => e.OficioId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(e => new { e.OficioId, e.Fecha });
    }
}

public class OficioParticipanteConfiguration : IEntityTypeConfiguration<OficioParticipante>
{
    public void Configure(EntityTypeBuilder<OficioParticipante> b)
    {
        b.ToTable("OficiosParticipantes");
        b.Property(p => p.Nombre).HasMaxLength(300).IsRequired();
        b.Property(p => p.Email).HasMaxLength(320);

        b.HasOne(p => p.Oficio).WithMany(o => o.Participantes)
            .HasForeignKey(p => p.OficioId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(p => new { p.OficioId, p.Rol, p.Orden });
    }
}
