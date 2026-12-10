using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using civix_backend.Models;

namespace civix_backend.Data.Configurations
{
    /// <summary>Mapeo de dbo.ParametrosTributarios (database/scripts/011_parametros_tributarios_aiu.sql).</summary>
    public class ParametrosTributariosConfig : IEntityTypeConfiguration<ParametrosTributarios>
    {
        public void Configure(EntityTypeBuilder<ParametrosTributarios> entity)
        {
            entity.ToTable("ParametrosTributarios", "dbo");

            entity.HasKey(p => p.Id);

            // Una sola fila con Id = 1: el valor lo pone la aplicación, no la base.
            entity.Property(p => p.Id).ValueGeneratedNever();

            entity.Property(p => p.PorcentajeIva).HasColumnType("decimal(5,2)");
            entity.Property(p => p.PorcentajeRetencionConstruccion).HasColumnType("decimal(5,2)");
            entity.Property(p => p.ValorUvt).HasColumnType("decimal(18,2)");
            entity.Property(p => p.BaseMinimaRetencionUvt).HasColumnType("decimal(9,2)");
            entity.Property(p => p.AdministracionPorDefecto).HasColumnType("decimal(5,2)");
            entity.Property(p => p.ImprevistosPorDefecto).HasColumnType("decimal(5,2)");
            entity.Property(p => p.UtilidadPorDefecto).HasColumnType("decimal(5,2)");
            entity.Property(p => p.FechaActualizacion).HasColumnType("datetime2");

            entity.HasOne<Usuario>()
                  .WithMany()
                  .HasForeignKey(p => p.ActualizadoPorUsuarioId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("FK_ParametrosTributarios_Usuarios");
        }
    }
}
