using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Asociados;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class TipoAsociadoConfiguration : IEntityTypeConfiguration<TipoAsociado>
{
    public void Configure(EntityTypeBuilder<TipoAsociado> b)
    {
        b.Property(t => t.Nombre).HasMaxLength(60).IsRequired();
        b.HasIndex(t => t.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(t => t.Descripcion).HasMaxLength(200);
    }
}

public class AsociadoConfiguration : IEntityTypeConfiguration<Asociado>
{
    public void Configure(EntityTypeBuilder<Asociado> b)
    {
        b.ToTable("Asociados");
        b.Property(a => a.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(a => a.Codigo).IsUnique();
        b.Property(a => a.RazonSocial).HasMaxLength(200).IsRequired();
        b.Property(a => a.NombreComercial).HasMaxLength(200);
        b.Property(a => a.IdentificacionFiscal).HasMaxLength(30).IsRequired();
        // Identificación fiscal única solo entre registros vivos
        b.HasIndex(a => a.IdentificacionFiscal).IsUnique().HasFilter("Anulado = 0");
        b.Property(a => a.Telefono).HasMaxLength(30);
        b.Property(a => a.Email).HasMaxLength(150);
        b.Property(a => a.Direccion).HasMaxLength(250);
        b.Property(a => a.Ciudad).HasMaxLength(80);
        b.Property(a => a.Pais).HasMaxLength(80);
        b.Property(a => a.Notas).HasMaxLength(1000);

        b.HasMany(a => a.Tipos).WithOne().HasForeignKey(t => t.AsociadoId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(a => a.Documentos).WithOne(d => d.Asociado).HasForeignKey(d => d.AsociadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(a => a.Contactos).WithOne(c => c.Asociado).HasForeignKey(c => c.AsociadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(a => a.Interacciones).WithOne(i => i.Asociado).HasForeignKey(i => i.AsociadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(a => a.Evaluaciones).WithOne(e => e.Asociado).HasForeignKey(e => e.AsociadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(a => a.Homologaciones).WithOne(h => h.Asociado).HasForeignKey(h => h.AsociadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AsociadoTipoConfiguration : IEntityTypeConfiguration<AsociadoTipo>
{
    public void Configure(EntityTypeBuilder<AsociadoTipo> b)
    {
        b.ToTable("AsociadosTipos");
        b.HasKey(t => new { t.AsociadoId, t.TipoAsociadoId });
        b.HasOne(t => t.TipoAsociado).WithMany().HasForeignKey(t => t.TipoAsociadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class TipoDocumentoConfiguration : IEntityTypeConfiguration<TipoDocumento>
{
    public void Configure(EntityTypeBuilder<TipoDocumento> b)
    {
        b.Property(t => t.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(t => t.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class DocumentoAsociadoConfiguration : IEntityTypeConfiguration<DocumentoAsociado>
{
    public void Configure(EntityTypeBuilder<DocumentoAsociado> b)
    {
        b.ToTable("DocumentosAsociado");
        b.Property(d => d.NombreArchivo).HasMaxLength(260).IsRequired();
        b.Property(d => d.RutaAlmacenada).HasMaxLength(300).IsRequired();
        b.Property(d => d.Observaciones).HasMaxLength(500);
        b.HasIndex(d => new { d.AsociadoId, d.TipoDocumentoId });
        b.HasIndex(d => d.FechaVencimiento);
        b.HasOne(d => d.TipoDocumento).WithMany().HasForeignKey(d => d.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ChecklistConfiguration : IEntityTypeConfiguration<ChecklistPlantilla>
{
    public void Configure(EntityTypeBuilder<ChecklistPlantilla> b)
    {
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.HasOne(c => c.TipoAsociado).WithMany().HasForeignKey(c => c.TipoAsociadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistPlantillaItem>
{
    public void Configure(EntityTypeBuilder<ChecklistPlantillaItem> b)
    {
        b.Property(i => i.Descripcion).HasMaxLength(250).IsRequired();
        b.HasOne(i => i.ChecklistPlantilla).WithMany(c => c.Items).HasForeignKey(i => i.ChecklistPlantillaId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(i => i.TipoDocumento).WithMany().HasForeignKey(i => i.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class HomologacionConfiguration : IEntityTypeConfiguration<Homologacion>
{
    public void Configure(EntityTypeBuilder<Homologacion> b)
    {
        b.Property(h => h.ResueltaPor).HasMaxLength(256);
        b.Property(h => h.Observaciones).HasMaxLength(1000);
        b.HasIndex(h => new { h.AsociadoId, h.Estado });
        b.HasOne(h => h.ChecklistPlantilla).WithMany().HasForeignKey(h => h.ChecklistPlantillaId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class HomologacionItemConfiguration : IEntityTypeConfiguration<HomologacionItem>
{
    public void Configure(EntityTypeBuilder<HomologacionItem> b)
    {
        b.Property(i => i.Observaciones).HasMaxLength(500);
        b.HasOne(i => i.Homologacion).WithMany(h => h.Items).HasForeignKey(i => i.HomologacionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(i => i.PlantillaItem).WithMany().HasForeignKey(i => i.PlantillaItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(i => i.Documento).WithMany().HasForeignKey(i => i.DocumentoAsociadoId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class ContactoConfiguration : IEntityTypeConfiguration<ContactoAsociado>
{
    public void Configure(EntityTypeBuilder<ContactoAsociado> b)
    {
        b.ToTable("ContactosAsociado");
        b.Property(c => c.Nombre).HasMaxLength(150).IsRequired();
        b.Property(c => c.Cargo).HasMaxLength(100);
        b.Property(c => c.Telefono).HasMaxLength(30);
        b.Property(c => c.Email).HasMaxLength(150);
        b.HasOne(c => c.Asociado).WithMany(a => a.Contactos).HasForeignKey(c => c.AsociadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class InteraccionConfiguration : IEntityTypeConfiguration<Interaccion>
{
    public void Configure(EntityTypeBuilder<Interaccion> b)
    {
        b.Property(i => i.Resumen).HasMaxLength(1000).IsRequired();
        b.Property(i => i.RegistradaPor).HasMaxLength(256).IsRequired();
        b.HasIndex(i => new { i.AsociadoId, i.Fecha });
        b.HasOne(i => i.Asociado).WithMany(a => a.Interacciones).HasForeignKey(i => i.AsociadoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(i => i.Contacto).WithMany(c => c.Interacciones).HasForeignKey(i => i.ContactoId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class EvaluacionConfiguration : IEntityTypeConfiguration<EvaluacionProveedor>
{
    public void Configure(EntityTypeBuilder<EvaluacionProveedor> b)
    {
        b.ToTable("EvaluacionesProveedor");
        b.HasIndex(e => new { e.AsociadoId, e.Anio, e.Mes }).IsUnique().HasFilter("Anulado = 0");
        b.Property(e => e.Comentarios).HasMaxLength(1000);
        b.Property(e => e.EvaluadoPor).HasMaxLength(256).IsRequired();
        b.HasOne(e => e.Asociado).WithMany(a => a.Evaluaciones).HasForeignKey(e => e.AsociadoId).OnDelete(DeleteBehavior.Restrict);
    }
}
