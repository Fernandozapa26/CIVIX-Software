using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using civix_backend.Models;

namespace civix_backend.Data.Configurations
{
    /// <summary>Mapeo de dbo.GastosObra (database/scripts/010_gastos_pagos_obra.sql).</summary>
    public class GastoObraConfig : IEntityTypeConfiguration<GastoObra>
    {
        public void Configure(EntityTypeBuilder<GastoObra> entity)
        {
            entity.ToTable("GastosObra", "dbo");

            entity.HasKey(g => g.Id);
            entity.Property(g => g.Id).ValueGeneratedOnAdd();

            entity.Property(g => g.Categoria).HasMaxLength(30).IsRequired();
            entity.Property(g => g.Concepto).HasMaxLength(250).IsRequired();
            entity.Property(g => g.ProveedorNombre).HasMaxLength(150).IsRequired();
            entity.Property(g => g.ProveedorDocumento).HasMaxLength(20);
            entity.Property(g => g.NumeroSoporte).HasMaxLength(50).IsRequired();
            entity.Property(g => g.FechaGasto).HasColumnType("date").IsRequired();
            entity.Property(g => g.ValorBase).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(g => g.ValorIva).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(g => g.ValorTotal).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(g => g.Observacion).HasMaxLength(500);
            entity.Property(g => g.ArchivoSoporte).HasMaxLength(60);

            entity.Property(g => g.FechaRegistro)
                  .HasColumnType("datetime2")
                  .HasDefaultValueSql("SYSDATETIME()");

            entity.HasIndex(g => g.ObraId).HasDatabaseName("IX_GastosObra_ObraId");

            entity.HasOne(g => g.Obra)
                  .WithMany()
                  .HasForeignKey(g => g.ObraId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("FK_GastosObra_Obras");

            entity.HasOne(g => g.RegistradoPor)
                  .WithMany()
                  .HasForeignKey(g => g.RegistradoPorUsuarioId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("FK_GastosObra_Usuarios");
        }
    }

    /// <summary>Mapeo de dbo.PagosObra (database/scripts/010_gastos_pagos_obra.sql).</summary>
    public class PagoObraConfig : IEntityTypeConfiguration<PagoObra>
    {
        public void Configure(EntityTypeBuilder<PagoObra> entity)
        {
            entity.ToTable("PagosObra", "dbo");

            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedOnAdd();

            entity.Property(p => p.Tipo).HasMaxLength(20).IsRequired();
            entity.Property(p => p.Valor).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(p => p.FechaPago).HasColumnType("date").IsRequired();
            entity.Property(p => p.MedioPago).HasMaxLength(20).IsRequired();
            entity.Property(p => p.Referencia).HasMaxLength(100);
            entity.Property(p => p.Observacion).HasMaxLength(500);

            entity.Property(p => p.FechaRegistro)
                  .HasColumnType("datetime2")
                  .HasDefaultValueSql("SYSDATETIME()");

            entity.HasIndex(p => p.ObraId).HasDatabaseName("IX_PagosObra_ObraId");

            entity.HasOne(p => p.Obra)
                  .WithMany()
                  .HasForeignKey(p => p.ObraId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("FK_PagosObra_Obras");

            entity.HasOne(p => p.RegistradoPor)
                  .WithMany()
                  .HasForeignKey(p => p.RegistradoPorUsuarioId)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("FK_PagosObra_Usuarios");
        }
    }
}
