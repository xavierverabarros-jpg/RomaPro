using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class CotizacionConfiguration : IEntityTypeConfiguration<Cotizacion>
{
    public void Configure(EntityTypeBuilder<Cotizacion> b)
    {
        b.ToTable("Cotizaciones");
        b.Property(c => c.Observaciones).HasMaxLength(1000);
        b.Property(c => c.CostoTotal).HasColumnType("decimal(18,2)");
        b.Property(c => c.AdjudicadaPor).HasMaxLength(256);

        b.HasOne(c => c.Requisicion).WithMany()
            .HasForeignKey(c => c.RequisicionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(c => c.Asociado).WithMany()
            .HasForeignKey(c => c.AsociadoId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(c => new { c.RequisicionId, c.AsociadoId });
        b.HasIndex(c => new { c.RequisicionId, c.Estado });
        b.HasIndex(c => c.Adjudicada);

        b.HasMany(c => c.Detalles).WithOne(d => d.Cotizacion)
            .HasForeignKey(d => d.CotizacionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CotizacionDetalleConfiguration : IEntityTypeConfiguration<CotizacionDetalle>
{
    public void Configure(EntityTypeBuilder<CotizacionDetalle> b)
    {
        b.ToTable("CotizacionesDetalles");
        b.Property(d => d.Cantidad).HasColumnType("decimal(18,2)");
        b.Property(d => d.PrecioCotizado).HasColumnType("decimal(18,2)");

        b.HasOne(d => d.RequisicionItem).WithMany()
            .HasForeignKey(d => d.RequisicionItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(d => d.CotizacionId);
    }
}
