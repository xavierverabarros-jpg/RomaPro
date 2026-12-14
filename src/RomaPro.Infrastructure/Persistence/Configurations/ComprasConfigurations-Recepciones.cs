using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class RecepcionOCConfiguration : IEntityTypeConfiguration<RecepcionOC>
{
    public void Configure(EntityTypeBuilder<RecepcionOC> b)
    {
        b.ToTable("RecepcionesOC");
        b.Property(r => r.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(r => r.Codigo).IsUnique();
        b.Property(r => r.DocumentoProveedor).HasMaxLength(100);
        b.Property(r => r.Observaciones).HasMaxLength(1000);
        b.Property(r => r.RegistradoPor).HasMaxLength(256).IsRequired();

        b.HasOne(r => r.OrdenCompra).WithMany()
            .HasForeignKey(r => r.OrdenCompraId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(r => r.BodegaDestino).WithMany()
            .HasForeignKey(r => r.BodegaDestinoId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(r => new { r.OrdenCompraId, r.FechaRecepcion });

        b.HasMany(r => r.Lineas).WithOne(l => l.RecepcionOC)
            .HasForeignKey(l => l.RecepcionOCId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RecepcionOCLineaConfiguration : IEntityTypeConfiguration<RecepcionOCLinea>
{
    public void Configure(EntityTypeBuilder<RecepcionOCLinea> b)
    {
        b.ToTable("RecepcionesOCLineas");
        b.Property(l => l.CantidadPedida).HasColumnType("decimal(18,2)");
        b.Property(l => l.CantidadRecibida).HasColumnType("decimal(18,2)");
        b.Property(l => l.CostoUnitarioReal).HasColumnType("decimal(18,2)");
        b.Property(l => l.Observaciones).HasMaxLength(500);

        b.HasOne(l => l.RequisicionItem).WithMany()
            .HasForeignKey(l => l.RequisicionItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(l => l.RecepcionOCId);
    }
}
