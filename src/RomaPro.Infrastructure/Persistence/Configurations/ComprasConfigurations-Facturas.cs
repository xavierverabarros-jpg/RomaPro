using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Compras;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class FacturaOCConfiguration : IEntityTypeConfiguration<FacturaOC>
{
    public void Configure(EntityTypeBuilder<FacturaOC> b)
    {
        b.ToTable("FacturasOC");
        b.Property(f => f.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(f => f.Codigo).IsUnique();
        b.Property(f => f.NumeroFactura).HasMaxLength(50).IsRequired();
        b.Property(f => f.MontoFacturado).HasColumnType("decimal(18,2)");
        b.Property(f => f.MontoOC).HasColumnType("decimal(18,2)");
        b.Property(f => f.MontoRecibidoValorizado).HasColumnType("decimal(18,2)");
        b.Property(f => f.Diferencia).HasColumnType("decimal(18,2)");
        b.Property(f => f.CondicionPago).HasMaxLength(100);
        b.Property(f => f.Observaciones).HasMaxLength(1000);
        b.Property(f => f.ComentarioConciliacion).HasMaxLength(1000);
        b.Property(f => f.ConciliadaPor).HasMaxLength(256);
        b.Property(f => f.AnuladaPor).HasMaxLength(256);
        b.Property(f => f.MotivoAnulacion).HasMaxLength(500);
        b.Property(f => f.NombreArchivo).HasMaxLength(260);

        b.HasOne(f => f.OrdenCompra).WithMany()
            .HasForeignKey(f => f.OrdenCompraId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(f => new { f.OrdenCompraId, f.NumeroFactura });
        b.HasIndex(f => new { f.Estado, f.FechaFactura });
    }
}
