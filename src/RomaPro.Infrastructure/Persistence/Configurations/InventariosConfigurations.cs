using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RomaPro.Domain.Entities.Compras;
using RomaPro.Domain.Entities.Inventarios;

namespace RomaPro.Infrastructure.Persistence.Configurations;

public class ArticuloConfiguration : IEntityTypeConfiguration<Articulo>
{
    public void Configure(EntityTypeBuilder<Articulo> b)
    {
        b.ToTable("Articulos");
        b.Property(a => a.Codigo).HasMaxLength(30).IsRequired();
        b.HasIndex(a => a.Codigo).IsUnique();
        b.Property(a => a.Nombre).HasMaxLength(200).IsRequired();
        b.Property(a => a.StockMinimo).HasColumnType("decimal(18,2)");
        b.Property(a => a.PrecioReferencia).HasColumnType("decimal(18,2)");
        b.Property(a => a.ImagenRuta).HasMaxLength(300);
        b.Property(a => a.ImagenNombre).HasMaxLength(260);
        b.HasOne(a => a.Categoria).WithMany().HasForeignKey(a => a.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(a => a.UnidadMedida).WithMany().HasForeignKey(a => a.UnidadMedidaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(a => new { a.CategoriaId, a.Activo });
    }
}

public class ArticuloCategoriaConfiguration : IEntityTypeConfiguration<ArticuloCategoria>
{
    public void Configure(EntityTypeBuilder<ArticuloCategoria> b)
    {
        b.ToTable("ArticulosCategorias");
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class UnidadMedidaConfiguration : IEntityTypeConfiguration<UnidadMedida>
{
    public void Configure(EntityTypeBuilder<UnidadMedida> b)
    {
        b.ToTable("UnidadesMedida");
        b.Property(u => u.Nombre).HasMaxLength(50).IsRequired();
        b.HasIndex(u => u.Nombre).IsUnique().HasFilter("Anulado = 0");
    }
}

public class BodegaConfiguration : IEntityTypeConfiguration<Bodega>
{
    public void Configure(EntityTypeBuilder<Bodega> b)
    {
        b.ToTable("Bodegas");
        b.Property(bd => bd.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(bd => bd.Nombre).IsUnique().HasFilter("Anulado = 0");
        b.Property(bd => bd.Direccion).HasMaxLength(300);
        b.HasMany(bd => bd.Ubicaciones).WithOne(u => u.Bodega).HasForeignKey(u => u.BodegaId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class BodegaUbicacionConfiguration : IEntityTypeConfiguration<BodegaUbicacion>
{
    public void Configure(EntityTypeBuilder<BodegaUbicacion> b)
    {
        b.ToTable("BodegasUbicaciones");
        b.Property(u => u.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(u => new { u.BodegaId, u.Codigo }).IsUnique().HasFilter("Anulado = 0");
        b.Property(u => u.Pasillo).HasMaxLength(20);
        b.Property(u => u.Estante).HasMaxLength(20);
        b.Property(u => u.Nivel).HasMaxLength(20);
        b.Property(u => u.Descripcion).HasMaxLength(200);
    }
}

public class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> b)
    {
        b.ToTable("MovimientosInventario");
        b.Property(m => m.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(m => m.Codigo).IsUnique();
        b.Property(m => m.Cantidad).HasColumnType("decimal(18,2)");
        b.Property(m => m.CostoUnitario).HasColumnType("decimal(18,2)");
        b.Property(m => m.DocumentoOrigen).HasMaxLength(50);
        b.Property(m => m.Observaciones).HasMaxLength(500);
        b.Property(m => m.RegistradoPor).HasMaxLength(256);

        b.HasOne(m => m.Articulo).WithMany().HasForeignKey(m => m.ArticuloId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.Bodega).WithMany().HasForeignKey(m => m.BodegaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.BodegaDestino).WithMany().HasForeignKey(m => m.BodegaDestinoId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(m => new { m.ArticuloId, m.Fecha });
        b.HasIndex(m => new { m.BodegaId, m.Fecha });
        b.HasIndex(m => m.OrdenCompraId);
        b.HasIndex(m => m.OrdenTrabajoId);
        b.HasIndex(m => m.ConteoFisicoId);

        // Trazabilidad lote/serie (opcional)
        b.Property(m => m.Lote).HasMaxLength(50);
        b.Property(m => m.NumeroSerie).HasMaxLength(80);
        b.HasIndex(m => new { m.ArticuloId, m.BodegaId, m.Lote });
    }
}

public class KardexLineaConfiguration : IEntityTypeConfiguration<KardexLinea>
{
    public void Configure(EntityTypeBuilder<KardexLinea> b)
    {
        b.ToTable("KardexLineas");
        b.Property(k => k.Entrada).HasColumnType("decimal(18,2)");
        b.Property(k => k.Salida).HasColumnType("decimal(18,2)");
        b.Property(k => k.CostoUnitario).HasColumnType("decimal(18,2)");
        b.Property(k => k.CostoTotal).HasColumnType("decimal(18,2)");
        b.Property(k => k.SaldoCantidad).HasColumnType("decimal(18,2)");
        b.Property(k => k.SaldoValor).HasColumnType("decimal(18,2)");
        b.Property(k => k.CostoPromedio).HasColumnType("decimal(18,2)");
        b.Property(k => k.DocumentoOrigen).HasMaxLength(50);
        b.Property(k => k.Lote).HasMaxLength(50);
        b.Property(k => k.NumeroSerie).HasMaxLength(80);

        b.HasOne(k => k.Movimiento).WithMany().HasForeignKey(k => k.MovimientoId).OnDelete(DeleteBehavior.Cascade);
        // La secuencia del kardex por artículo+bodega
        b.HasIndex(k => new { k.ArticuloId, k.BodegaId, k.Fecha });
        b.HasIndex(k => new { k.ArticuloId, k.BodegaId, k.Lote });
    }
}

public class ConteoFisicoConfiguration : IEntityTypeConfiguration<ConteoFisico>
{
    public void Configure(EntityTypeBuilder<ConteoFisico> b)
    {
        b.ToTable("ConteosFisicos");
        b.Property(c => c.Codigo).HasMaxLength(20).IsRequired();
        b.HasIndex(c => c.Codigo).IsUnique();
        b.Property(c => c.Observaciones).HasMaxLength(1000);
        b.Property(c => c.MotivoAnulacion).HasMaxLength(500);
        b.Property(c => c.CerradoPor).HasMaxLength(256);
        b.Property(c => c.AnuladoPor).HasMaxLength(256);

        b.HasOne(c => c.Bodega).WithMany().HasForeignKey(c => c.BodegaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(c => new { c.BodegaId, c.Estado });

        b.HasMany(c => c.Lineas).WithOne(l => l.ConteoFisico).HasForeignKey(l => l.ConteoFisicoId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ConteoFisicoLineaConfiguration : IEntityTypeConfiguration<ConteoFisicoLinea>
{
    public void Configure(EntityTypeBuilder<ConteoFisicoLinea> b)
    {
        b.ToTable("ConteosFisicosLineas");
        b.Property(l => l.CantidadSistema).HasColumnType("decimal(18,2)");
        b.Property(l => l.CantidadFisica).HasColumnType("decimal(18,2)");
        b.Property(l => l.Observaciones).HasMaxLength(500);

        b.HasOne(l => l.Articulo).WithMany().HasForeignKey(l => l.ArticuloId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(l => new { l.ConteoFisicoId, l.ArticuloId });
    }
}
