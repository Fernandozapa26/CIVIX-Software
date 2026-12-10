
using Microsoft.EntityFrameworkCore;
using civix_backend.Models;

namespace civix_backend.Data
{
    public class CivixDbContext : DbContext
    {
        public CivixDbContext(
            DbContextOptions<CivixDbContext> options)
            : base(options)
        {
        }

        public DbSet<Material> Materiales { get; set; } = null!;

        public DbSet<Cotizacion> Cotizaciones { get; set; } = null!;

        public DbSet<CotizacionDetalle> CotizacionDetalles { get; set; } = null!;

        // --- Usuarios y seguridad ---
        public DbSet<Usuario> Usuarios { get; set; } = null!;

        public DbSet<Rol> Roles { get; set; } = null!;

        public DbSet<UsuarioRol> UsuariosRoles { get; set; } = null!;

        public DbSet<ObraUsuario> ObraUsuarios { get; set; } = null!;

        // --- Obras y materiales por obra ---
        public DbSet<Obra> Obras { get; set; } = null!;

        public DbSet<Avance> Avances { get; set; } = null!;

        public DbSet<ObraMaterial> ObraMateriales { get; set; } = null!;

        public DbSet<RetiroMaterial> RetirosMaterial { get; set; } = null!;

        // --- Control financiero de la obra (script 010) ---
        public DbSet<GastoObra> GastosObra { get; set; } = null!;

        public DbSet<PagoObra> PagosObra { get; set; } = null!;

        // --- Documento soporte con consecutivo (script 014) ---
        public DbSet<ConsecutivoDocumentoSoporte> ConsecutivosDocumentoSoporte { get; set; } = null!;

        // --- Parámetros tributarios para cotizar (script 011) ---
        public DbSet<ParametrosTributarios> ParametrosTributarios { get; set; } = null!;

        // --- Auditoría (script 013): la escribe AuditoriaInterceptor ---
        public DbSet<RegistroAuditoria> Auditoria { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Aplica todas las clases de Data/Configurations (MaterialConfig, UsuarioConfig, etc.)
            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(CivixDbContext).Assembly
            );
        }
    }
}
