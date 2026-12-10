using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using civix_backend.Data;
using civix_backend.Models;
using civix_backend.Tests.Infraestructura;

namespace civix_backend.Tests
{
    /// <summary>La auditoría registra automáticamente las creaciones, modificaciones y eliminaciones.</summary>
    public class AuditoriaInterceptorTests : IDisposable
    {
        private readonly SqliteConnection _conexion = new("DataSource=:memory:");
        private readonly DbContextOptions<CivixDbContext> _opciones;

        public AuditoriaInterceptorTests()
        {
            _conexion.Open();
            _opciones = new DbContextOptionsBuilder<CivixDbContext>()
                .UseSqlite(_conexion)
                .AddInterceptors(new AuditoriaInterceptor(new HttpContextAccessor()))
                .Options;

            using var ctx = new ContextoPrueba(_opciones);
            ctx.Database.EnsureCreated();
        }

        public void Dispose() => _conexion.Dispose();

        [Fact]
        public async Task CrearModificarYEliminar_QuedanEnLaAuditoria()
        {
            int obraId;
            using (var ctx = new ContextoPrueba(_opciones))
            {
                var obra = new Obra { Nombre = "Bodega", Estado = "En planeación", Presupuesto = 100m, FechaCreacion = DateTime.Now };
                ctx.Obras.Add(obra);
                await ctx.SaveChangesAsync();
                obraId = obra.Id;

                obra.Presupuesto = 250m;
                await ctx.SaveChangesAsync();

                ctx.Obras.Remove(obra);
                await ctx.SaveChangesAsync();
            }

            using var verificacion = new ContextoPrueba(_opciones);
            var registros = await verificacion.Auditoria
                .Where(a => a.Entidad == nameof(Obra))
                .OrderBy(a => a.Id)
                .ToListAsync();

            Assert.Equal(new[] { AccionesAuditoria.Crear, AccionesAuditoria.Modificar, AccionesAuditoria.Eliminar },
                registros.Select(r => r.Accion));
            Assert.All(registros, r => Assert.Equal(obraId.ToString(), r.EntidadId));
            Assert.Contains("Presupuesto: 100 → 250", registros[1].Detalle);
        }

        [Fact]
        public async Task ElHashDeLaContrasenaNuncaSeEscribe()
        {
            using (var ctx = new ContextoPrueba(_opciones))
            {
                ctx.Usuarios.Add(new Usuario
                {
                    Nombre = "Prueba",
                    Correo = "prueba@empresa.com",
                    PasswordHash = "HASH-SECRETO",
                    Activo = true,
                    FechaCreacion = DateTime.Now
                });
                await ctx.SaveChangesAsync();
            }

            using var verificacion = new ContextoPrueba(_opciones);
            var registro = await verificacion.Auditoria.SingleAsync(a => a.Entidad == nameof(Usuario));

            Assert.DoesNotContain("HASH-SECRETO", registro.Detalle);
        }
    }
}
