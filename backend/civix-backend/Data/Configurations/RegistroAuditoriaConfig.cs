using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using civix_backend.Models;

namespace civix_backend.Data.Configurations
{
    /// <summary>Mapeo de dbo.Auditoria (database/scripts/013_auditoria.sql).</summary>
    public class RegistroAuditoriaConfig : IEntityTypeConfiguration<RegistroAuditoria>
    {
        public void Configure(EntityTypeBuilder<RegistroAuditoria> entity)
        {
            entity.ToTable("Auditoria", "dbo");

            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).ValueGeneratedOnAdd();

            entity.Property(a => a.Fecha).HasColumnType("datetime2").IsRequired();
            entity.Property(a => a.UsuarioNombre).HasMaxLength(150);
            entity.Property(a => a.Accion).HasMaxLength(10).IsRequired();
            entity.Property(a => a.Entidad).HasMaxLength(60).IsRequired();
            entity.Property(a => a.EntidadId).HasMaxLength(40);
            entity.Property(a => a.Detalle).HasMaxLength(4000);
            entity.Property(a => a.DireccionIp).HasMaxLength(45);

            entity.HasIndex(a => a.Fecha).HasDatabaseName("IX_Auditoria_Fecha");
            entity.HasIndex(a => new { a.Entidad, a.EntidadId }).HasDatabaseName("IX_Auditoria_Entidad");

            // Sin llave foránea a Usuarios: la auditoría se conserva aunque el usuario cambie.
        }
    }
}
