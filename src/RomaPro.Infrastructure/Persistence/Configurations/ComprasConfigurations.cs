using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.Inventarios;
using RomaPro.Domain.Entities.TalentoHumano;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class ConfiguracionComprasConfiguration : IEntityTypeConfiguration<ConfiguracionCompras>
{
    public void Configure(EntityTypeBuilder<ConfiguracionCompras> b)
    {
        b.ToTable("ConfiguracionesCompras");
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(c => c.Nivel1HastaMonto).HasColumnType("decimal(18,2)");
        b.Property(c => c.Nivel2HastaMonto).HasColumnType("decimal(18,2)");
    }
}

public class RequisicionConfiguration : IEntityTypeConfiguration<Requisicion>
{
    public void Configure(EntityTypeBuilder<Requisicion> b)
    {
        b.ToTable("Requisiciones");
        b.Property(r => r.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(r => r.Codigo).IsUnique();
        b.Property(r => r.SolicitantePor).HasMaxLength(200).IsRequired();
        b.Property(r => r.SolicitanteUsuarioId).HasMaxLength(450).IsRequired();
        b.Property(r => r.Justificacion).HasMaxLength(1000).IsRequired();
        b.Property(r => r.MontoTotal).HasColumnType("decimal(18,2)");
        b.Property(r => r.NombreArchivo).HasMaxLength(260);
        b.Property(r => r.RutaAlmacenada).HasMaxLength(300);
        b.Property(r => r.AprobadaPorNivel1Por).HasMaxLength(256);
        b.Property(r => r.AprobadaPorNivel2Por).HasMaxLength(256);
        b.Property(r => r.AprobadaPorNivel3Por).HasMaxLength(256);
        b.Property(r => r.MotivoRechazo).HasMaxLength(500);

        b.HasOne(r => r.Area).WithMany().HasForeignKey(r => r.AreaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(r => r.Asociado).WithMany().HasForeignKey(r => r.AsociadoId).OnDelete(DeleteBehavior.Restrict);

        // Índices de colas de aprobación y listados
        b.HasIndex(r => new { r.Estado, r.NivelActual });
        b.HasIndex(r => new { r.SolicitanteUsuarioId, r.Estado });
        b.HasIndex(r => new { r.AreaId, r.Estado });
        b.HasIndex(r => new { r.AsociadoId, r.Estado });

        b.HasMany(r => r.Items).WithOne(i => i.Requisicion).HasForeignKey(i => i.RequisicionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RequisicionItemConfiguration : IEntityTypeConfiguration<RequisicionItem>
{
    public void Configure(EntityTypeBuilder<RequisicionItem> b)
    {
        b.ToTable("RequisicionesItems");
        b.Property(i => i.Descripcion).HasMaxLength(250).IsRequired();
        b.Property(i => i.Cantidad).HasColumnType("decimal(18,2)");
        b.Property(i => i.PrecioUnitarioEstimado).HasColumnType("decimal(18,2)");
        b.Ignore(i => i.Subtotal);
        b.HasOne(i => i.Articulo).WithMany()
            .HasForeignKey(i => i.ArticuloId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(i => new { i.RequisicionId, i.Orden });
    }
}

public class OrdenDeCompraConfiguration : IEntityTypeConfiguration<OrdenDeCompra>
{
    public void Configure(EntityTypeBuilder<OrdenDeCompra> b)
    {
        b.ToTable("OrdenesCompra");
        b.Property(o => o.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(o => o.Codigo).IsUnique();
        b.Property(o => o.MontoTotal).HasColumnType("decimal(18,2)");
        b.Property(o => o.Observaciones).HasMaxLength(500);
        b.Property(o => o.MotivoAnulacion).HasMaxLength(500);
        b.Property(o => o.EnviadaPor).HasMaxLength(256);
        b.Property(o => o.RecibidaPor).HasMaxLength(256);
        b.Property(o => o.AnuladaPor).HasMaxLength(256);

        b.HasOne(o => o.Requisicion).WithMany().HasForeignKey(o => o.RequisicionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.Asociado).WithMany().HasForeignKey(o => o.AsociadoId).OnDelete(DeleteBehavior.Restrict);

        // 1 OC viva por requisición (permite re-emisión tras anular)
        b.HasIndex(o => o.RequisicionId).IsUnique().HasFilter("Anulado = 0");
        b.HasIndex(o => new { o.AsociadoId, o.Estado });
        b.HasIndex(o => new { o.Estado, o.FechaOrden });
    }
}
